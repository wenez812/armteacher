using ArmTeacher.Data;
using ArmTeacher.Models;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace ArmTeacher.Services;

public class DatabaseService
{
    private readonly DbContextOptions<SchoolDbContext> _options;
    public DatabaseService(string connectionString)
    {
        _options = new DbContextOptionsBuilder<SchoolDbContext>()
            .UseNpgsql(connectionString)
            .Options;
    }
    public SchoolDbContext CreateContext() => new(_options);

    public async Task<Teacher?> FindTeacherAsync(string login)
    {
        await using var db = CreateContext();
        return await db.Teachers.AsNoTracking().FirstOrDefaultAsync(x => x.Login == login);
    }

    public async Task<List<GroupRow>> GetGroupsAsync(string? search, string? cycle, string? sort)
    {
        await using var db = CreateContext();
        var query = db.StudyGroups.AsNoTracking()
            .Include(x => x.Subject).ThenInclude(x => x.Cycle)
            .Include(x => x.Teacher)
            .Select(x => new GroupRow
            {
                GroupId = x.GroupId,
                GroupNumber = x.GroupNumber,
                Subject = x.Subject.Name,
                Cycle = x.Subject.Cycle.Name,
                Teacher = x.Teacher.FullName,
                StartDate = x.StartDate,
                Enrolled = x.Enrollments.Count(e => e.Status == "Учится"),
                FreePlaces = x.MaxStudents - x.Enrollments.Count(e => e.Status == "Учится"),
                AverageGrade = x.Enrollments.SelectMany(e => e.Grades).Select(g => (double?)g.GradeValue).Average() ?? 0,
                RecentLessons = x.Lessons.Count(l => l.LessonDate >= DateOnly.FromDateTime(DateTime.Today.AddDays(-30))),
                CurrentYearGrades = x.Enrollments.SelectMany(e => e.Grades).Count(g => g.GradeDate.Year == DateTime.Today.Year),
                RecentAttendance = x.Lessons.Where(l => l.LessonDate >= DateOnly.FromDateTime(DateTime.Today.AddDays(-30)))
                    .SelectMany(l => l.Attendances).Count(a => a.Status == "Присутствовал"),
                RecentAttendanceTotal = x.Lessons.Where(l => l.LessonDate >= DateOnly.FromDateTime(DateTime.Today.AddDays(-30)))
                    .SelectMany(l => l.Attendances).Count()
            });
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(x => x.Subject.Contains(search) || x.Teacher.Contains(search) || x.GroupNumber.Contains(search));
        if (!string.IsNullOrWhiteSpace(cycle) && cycle != "Все циклы")
            query = query.Where(x => x.Cycle == cycle);
        query = sort switch
        {
            "Дата начала ↑" => query.OrderBy(x => x.StartDate),
            "Дата начала ↓" => query.OrderByDescending(x => x.StartDate),
            "Средний балл ↑" => query.OrderBy(x => x.AverageGrade),
            "Средний балл ↓" => query.OrderByDescending(x => x.AverageGrade),
            "Заполненность ↑" => query.OrderBy(x => x.Enrolled),
            "Заполненность ↓" => query.OrderByDescending(x => x.Enrolled),
            _ => query.OrderBy(x => x.GroupNumber)
        };
        return await query.ToListAsync();
    }

    // ===== Добавление / редактирование / удаление групп =====

    public async Task<List<LookupItem>> GetSubjectsAsync()
    {
        await using var db = CreateContext();
        return await db.Subjects.AsNoTracking().OrderBy(x => x.Name)
            .Select(x => new LookupItem(x.SubjectId, x.Name + " (" + x.Cycle.Name + ")")).ToListAsync();
    }

    public async Task<List<LookupItem>> GetTeachersAsync()
    {
        await using var db = CreateContext();
        return await db.Teachers.AsNoTracking().OrderBy(x => x.FullName)
            .Select(x => new LookupItem(x.TeacherId, x.FullName)).ToListAsync();
    }

    /// <summary>Определения CHECK-ограничений таблицы study_groups, упоминающие указанную колонку.</summary>
    private async Task<List<string>> GetCheckConstraintsAsync(string column)
    {
        try
        {
            await using var db = CreateContext();
            var defs = await db.Database.SqlQueryRaw<string>(
                "SELECT pg_get_constraintdef(oid) AS \"Value\" FROM pg_constraint WHERE conrelid = 'study_groups'::regclass AND contype = 'c'")
                .ToListAsync();
            return defs.Where(d => Regex.IsMatch(d, $@"\b{column}\b", RegexOptions.IgnoreCase)).ToList();
        }
        catch
        {
            return [];
        }
    }

    /// <summary>Допустимые значения статуса: из ограничения БД, а если его нет — те, что уже используются.</summary>
    public async Task<List<string>> GetStatusesAsync()
    {
        var fromCheck = new List<string>();
        foreach (var def in await GetCheckConstraintsAsync("status"))
            foreach (Match m in Regex.Matches(def, "'((?:[^']|'')*)'"))
                fromCheck.Add(m.Groups[1].Value.Replace("''", "'"));
        fromCheck = fromCheck.Distinct().ToList();
        if (fromCheck.Count > 0) return fromCheck;

        await using var db = CreateContext();
        return await db.StudyGroups.AsNoTracking().Select(x => x.Status).Distinct().OrderBy(x => x).ToListAsync();
    }

    /// <summary>Допустимые значения параллели: разбираем ограничение study_groups_parallel_check прямо из БД.</summary>
    public async Task<List<short>> GetAllowedParallelsAsync()
    {
        foreach (var def in await GetCheckConstraintsAsync("parallel"))
        {
            var values = ParseAllowedNumbers(def);
            if (values.Count > 0) return values;
        }

        try
        {
            await using var db = CreateContext();
            var existing = await db.StudyGroups.AsNoTracking().Select(x => x.Parallel).Distinct().OrderBy(x => x).ToListAsync();
            if (existing.Count > 0) return existing;
        }
        catch { /* возьмём запасной диапазон */ }

        return Enumerable.Range(1, 11).Select(x => (short)x).ToList();
    }

    private static List<short> ParseAllowedNumbers(string definition)
    {
        var text = Regex.Replace(definition, @"::\w+", "");           // убираем приведения типов (::smallint и т.п.)
        var result = new SortedSet<int>();

        var list = Regex.Match(text, @"ARRAY\s*\[(.*?)\]", RegexOptions.Singleline | RegexOptions.IgnoreCase);
        if (!list.Success) list = Regex.Match(text, @"\bIN\s*\((.*?)\)", RegexOptions.Singleline | RegexOptions.IgnoreCase);
        if (list.Success)
        {
            foreach (Match n in Regex.Matches(list.Groups[1].Value, @"-?\d+")) result.Add(int.Parse(n.Value));
        }
        else
        {
            int? min = null, max = null;
            var between = Regex.Match(text, @"BETWEEN\s*\(?\s*(\d+)\s*\)?\s*AND\s*\(?\s*(\d+)", RegexOptions.IgnoreCase);
            if (between.Success)
            {
                min = int.Parse(between.Groups[1].Value);
                max = int.Parse(between.Groups[2].Value);
            }
            else
            {
                var ge = Regex.Match(text, @">=\s*\(?\s*(\d+)");
                var gt = Regex.Match(text, @">\s*\(?\s*(\d+)");
                var le = Regex.Match(text, @"<=\s*\(?\s*(\d+)");
                var lt = Regex.Match(text, @"<\s*\(?\s*(\d+)");
                if (ge.Success) min = int.Parse(ge.Groups[1].Value); else if (gt.Success) min = int.Parse(gt.Groups[1].Value) + 1;
                if (le.Success) max = int.Parse(le.Groups[1].Value); else if (lt.Success) max = int.Parse(lt.Groups[1].Value) - 1;
            }

            if (min is not null && max is not null && max >= min && max - min <= 50)
            {
                for (var v = min.Value; v <= max.Value; v++) result.Add(v);
            }
            else
            {
                // вариант вида (parallel = 8) OR (parallel = 9) ...
                foreach (Match n in Regex.Matches(text, @"(?<![<>!])=\s*\(?\s*(\d+)")) result.Add(int.Parse(n.Groups[1].Value));
            }
        }

        return result.Where(v => v is >= short.MinValue and <= short.MaxValue).Select(v => (short)v).ToList();
    }

    public async Task<List<LookupItem>> GetGroupLookupAsync()
    {
        await using var db = CreateContext();
        return await db.StudyGroups.AsNoTracking().OrderBy(x => x.GroupNumber)
            .Select(x => new LookupItem(x.GroupId, x.GroupNumber + " — " + x.Subject.Name)).ToListAsync();
    }

    public async Task<GroupEditModel?> GetGroupAsync(long groupId)
    {
        await using var db = CreateContext();
        return await db.StudyGroups.AsNoTracking().Where(x => x.GroupId == groupId)
            .Select(x => new GroupEditModel
            {
                GroupId = x.GroupId,
                GroupNumber = x.GroupNumber,
                SubjectId = x.SubjectId,
                TeacherId = x.TeacherId,
                Parallel = x.Parallel,
                StartDate = x.StartDate,
                EndDate = x.EndDate,
                MaxStudents = x.MaxStudents,
                Status = x.Status
            }).FirstOrDefaultAsync();
    }

    /// <summary>Создаёт группу (GroupId == null) или обновляет существующую. Возвращает Id группы.</summary>
    public async Task<long> SaveGroupAsync(GroupEditModel m)
    {
        await using var db = CreateContext();
        var number = m.GroupNumber.Trim();
        var currentId = m.GroupId ?? 0;

        if (await db.StudyGroups.AnyAsync(x => x.GroupNumber == number && x.GroupId != currentId))
            throw new InvalidOperationException($"Группа с номером «{number}» уже существует.");

        StudyGroup entity;
        if (m.GroupId is long id)
        {
            entity = await db.StudyGroups.FirstOrDefaultAsync(x => x.GroupId == id)
                ?? throw new InvalidOperationException("Группа не найдена — возможно, её уже удалили.");
            var enrolled = await db.Enrollments.CountAsync(x => x.GroupId == id && x.Status == "Учится");
            if (m.MaxStudents < enrolled)
                throw new InvalidOperationException($"В группе уже учится {enrolled}, максимум не может быть меньше.");
        }
        else
        {
            entity = new StudyGroup();
            db.StudyGroups.Add(entity);
        }

        entity.GroupNumber = number;
        entity.SubjectId = m.SubjectId;
        entity.TeacherId = m.TeacherId;
        entity.Parallel = m.Parallel;
        entity.StartDate = m.StartDate;
        entity.EndDate = m.EndDate;
        entity.MaxStudents = m.MaxStudents;
        entity.Status = m.Status;

        await db.SaveChangesAsync();
        return entity.GroupId;
    }

    public async Task DeleteGroupAsync(long groupId)
    {
        await using var db = CreateContext();
        var students = await db.Enrollments.CountAsync(x => x.GroupId == groupId);
        var lessons = await db.Lessons.CountAsync(x => x.GroupId == groupId);
        if (students > 0 || lessons > 0)
            throw new InvalidOperationException($"Нельзя удалить группу: в ней записей об учениках — {students}, занятий — {lessons}.");

        var entity = await db.StudyGroups.FirstOrDefaultAsync(x => x.GroupId == groupId);
        if (entity is null) return;
        db.StudyGroups.Remove(entity);
        await db.SaveChangesAsync();
    }
}
public record LookupItem(long Id, string Name)
{
    public override string ToString() => Name;
}

public class GroupEditModel
{
    public long? GroupId { get; set; }
    public string GroupNumber { get; set; } = "";
    public long SubjectId { get; set; }
    public long TeacherId { get; set; }
    public short Parallel { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public int MaxStudents { get; set; }
    public string Status { get; set; } = "";
}
public class GroupRow
{
    public long GroupId { get; set; }
    public string GroupNumber { get; set; } = "";
    public string Subject { get; set; } = "";
    public string Cycle { get; set; } = "";
    public string Teacher { get; set; } = "";
    public DateOnly StartDate { get; set; }
    public int Enrolled { get; set; }
    public int FreePlaces { get; set; }
    public double AverageGrade { get; set; }
    public int RecentLessons { get; set; }
    public int CurrentYearGrades { get; set; }
    public int RecentAttendance { get; set; }
    public int RecentAttendanceTotal { get; set; }
    public double AttendancePercent => RecentAttendanceTotal == 0 ? 100 : 100.0 * RecentAttendance / RecentAttendanceTotal;
    public bool NeedsAttention => RecentLessons == 0 || CurrentYearGrades == 0;
    public bool LowAttendance => AttendancePercent < 60;
}
