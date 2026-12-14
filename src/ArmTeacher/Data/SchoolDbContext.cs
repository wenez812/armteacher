using ArmTeacher.Models;
using Microsoft.EntityFrameworkCore;

namespace ArmTeacher.Data;

public class SchoolDbContext(DbContextOptions<SchoolDbContext> options) : DbContext(options)
{
    public DbSet<Teacher> Teachers => Set<Teacher>();
    public DbSet<TeacherCycle> TeacherCycles => Set<TeacherCycle>();
    public DbSet<Subject> Subjects => Set<Subject>();
    public DbSet<StudyGroup> StudyGroups => Set<StudyGroup>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();
    public DbSet<Classroom> Classrooms => Set<Classroom>();
    public DbSet<Lesson> Lessons => Set<Lesson>();
    public DbSet<WorkType> WorkTypes => Set<WorkType>();
    public DbSet<GradingSetting> GradingSettings => Set<GradingSetting>();
    public DbSet<Grade> Grades => Set<Grade>();
    public DbSet<Attendance> Attendances => Set<Attendance>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Teacher>().ToTable("teachers").HasKey(x => x.TeacherId);
        model.Entity<Teacher>().Property(x => x.TeacherId).HasColumnName("teacher_id");
        model.Entity<Teacher>().Property(x => x.FullName).HasColumnName("full_name");
        model.Entity<Teacher>().Property(x => x.Login).HasColumnName("login");
        model.Entity<Teacher>().Property(x => x.Position).HasColumnName("position");

        model.Entity<TeacherCycle>().ToTable("teacher_cycles").HasKey(x => x.CycleId);
        model.Entity<TeacherCycle>().Property(x => x.CycleId).HasColumnName("cycle_id");
        model.Entity<TeacherCycle>().Property(x => x.Name).HasColumnName("name");

        model.Entity<Subject>().ToTable("subjects").HasKey(x => x.SubjectId);
        model.Entity<Subject>().Property(x => x.SubjectId).HasColumnName("subject_id");
        model.Entity<Subject>().Property(x => x.CycleId).HasColumnName("cycle_id");
        model.Entity<Subject>().Property(x => x.Name).HasColumnName("name");
        model.Entity<Subject>().Property(x => x.TotalHours).HasColumnName("total_hours");
        model.Entity<Subject>().Property(x => x.StudyForm).HasColumnName("study_form");
        model.Entity<Subject>().Property(x => x.HoursPerWeek).HasColumnName("hours_per_week");
        model.Entity<Subject>().HasOne(x => x.Cycle).WithMany(x => x.Subjects).HasForeignKey(x => x.CycleId);

        model.Entity<StudyGroup>().ToTable("study_groups").HasKey(x => x.GroupId);
        model.Entity<StudyGroup>().Property(x => x.GroupId).HasColumnName("group_id");
        model.Entity<StudyGroup>().Property(x => x.GroupNumber).HasColumnName("group_number");
        model.Entity<StudyGroup>().Property(x => x.SubjectId).HasColumnName("subject_id");
        model.Entity<StudyGroup>().Property(x => x.TeacherId).HasColumnName("teacher_id");
        model.Entity<StudyGroup>().Property(x => x.Parallel).HasColumnName("parallel");
        model.Entity<StudyGroup>().Property(x => x.StartDate).HasColumnName("start_date");
        model.Entity<StudyGroup>().Property(x => x.EndDate).HasColumnName("end_date");
        model.Entity<StudyGroup>().Property(x => x.MaxStudents).HasColumnName("max_students");
        model.Entity<StudyGroup>().Property(x => x.Status).HasColumnName("status");
        model.Entity<StudyGroup>().HasOne(x => x.Subject).WithMany(x => x.Groups).HasForeignKey(x => x.SubjectId);
        model.Entity<StudyGroup>().HasOne(x => x.Teacher).WithMany(x => x.Groups).HasForeignKey(x => x.TeacherId);

        model.Entity<Student>().ToTable("students").HasKey(x => x.StudentId);
        model.Entity<Student>().Property(x => x.StudentId).HasColumnName("student_id");
        model.Entity<Student>().Property(x => x.FullName).HasColumnName("full_name");
        model.Entity<Student>().Property(x => x.BirthDate).HasColumnName("birth_date");
        model.Entity<Student>().Property(x => x.Phone).HasColumnName("phone");
        model.Entity<Student>().Property(x => x.Email).HasColumnName("email");
        model.Entity<Student>().Property(x => x.Workplace).HasColumnName("workplace");
        model.Entity<Student>().Property(x => x.AdmissionDate).HasColumnName("admission_date");

        model.Entity<Enrollment>().ToTable("enrollments").HasKey(x => x.EnrollmentId);
        model.Entity<Enrollment>().Property(x => x.EnrollmentId).HasColumnName("enrollment_id");
        model.Entity<Enrollment>().Property(x => x.StudentId).HasColumnName("student_id");
        model.Entity<Enrollment>().Property(x => x.GroupId).HasColumnName("group_id");
        model.Entity<Enrollment>().Property(x => x.EnrollmentDate).HasColumnName("enrollment_date");
        model.Entity<Enrollment>().Property(x => x.ExemptFromAttendance).HasColumnName("exempt_from_attendance");
        model.Entity<Enrollment>().Property(x => x.Status).HasColumnName("status");
        model.Entity<Enrollment>().HasIndex(x => new { x.StudentId, x.GroupId }).IsUnique();
        model.Entity<Enrollment>().HasOne(x => x.Student).WithMany(x => x.Enrollments).HasForeignKey(x => x.StudentId);
        model.Entity<Enrollment>().HasOne(x => x.Group).WithMany(x => x.Enrollments).HasForeignKey(x => x.GroupId);

        model.Entity<Classroom>().ToTable("classrooms").HasKey(x => x.ClassroomId);
        model.Entity<Classroom>().Property(x => x.ClassroomId).HasColumnName("classroom_id");
        model.Entity<Classroom>().Property(x => x.RoomNumber).HasColumnName("room_number");
        model.Entity<Classroom>().Property(x => x.Capacity).HasColumnName("capacity");

        model.Entity<Lesson>().ToTable("lessons").HasKey(x => x.LessonId);
        model.Entity<Lesson>().Property(x => x.LessonId).HasColumnName("lesson_id");
        model.Entity<Lesson>().Property(x => x.GroupId).HasColumnName("group_id");
        model.Entity<Lesson>().Property(x => x.TeacherId).HasColumnName("teacher_id");
        model.Entity<Lesson>().Property(x => x.ClassroomId).HasColumnName("classroom_id");
        model.Entity<Lesson>().Property(x => x.LessonDate).HasColumnName("lesson_date");
        model.Entity<Lesson>().Property(x => x.StartTime).HasColumnName("start_time");
        model.Entity<Lesson>().Property(x => x.EndTime).HasColumnName("end_time");
        model.Entity<Lesson>().Property(x => x.Topic).HasColumnName("topic");
        model.Entity<Lesson>().HasOne(x => x.Group).WithMany(x => x.Lessons).HasForeignKey(x => x.GroupId);
        model.Entity<Lesson>().HasOne(x => x.Teacher).WithMany().HasForeignKey(x => x.TeacherId);
        model.Entity<Lesson>().HasOne(x => x.Classroom).WithMany(x => x.Lessons).HasForeignKey(x => x.ClassroomId);

        model.Entity<WorkType>().ToTable("work_types").HasKey(x => x.WorkTypeId);
        model.Entity<WorkType>().Property(x => x.WorkTypeId).HasColumnName("work_type_id");
        model.Entity<WorkType>().Property(x => x.Name).HasColumnName("name");
        model.Entity<WorkType>().Property(x => x.Weight).HasColumnName("weight");

        model.Entity<GradingSetting>().ToTable("grading_settings").HasKey(x => x.SettingId);
        model.Entity<GradingSetting>().Property(x => x.SettingId).HasColumnName("setting_id");
        model.Entity<GradingSetting>().Property(x => x.AbsenceThreshold).HasColumnName("absence_threshold");
        model.Entity<GradingSetting>().Property(x => x.ValidFrom).HasColumnName("valid_from");

        model.Entity<Grade>().ToTable("grades").HasKey(x => x.GradeId);
        model.Entity<Grade>().Property(x => x.GradeId).HasColumnName("grade_id");
        model.Entity<Grade>().Property(x => x.EnrollmentId).HasColumnName("enrollment_id");
        model.Entity<Grade>().Property(x => x.LessonId).HasColumnName("lesson_id");
        model.Entity<Grade>().Property(x => x.GradeDate).HasColumnName("grade_date");
        model.Entity<Grade>().Property(x => x.GradeValue).HasColumnName("grade_value");
        model.Entity<Grade>().Property(x => x.WorkTypeId).HasColumnName("work_type_id");
        model.Entity<Grade>().HasOne(x => x.Enrollment).WithMany(x => x.Grades).HasForeignKey(x => x.EnrollmentId);
        model.Entity<Grade>().HasOne(x => x.WorkType).WithMany().HasForeignKey(x => x.WorkTypeId);

        model.Entity<Attendance>().ToTable("attendance").HasKey(x => x.AttendanceId);
        model.Entity<Attendance>().Property(x => x.AttendanceId).HasColumnName("attendance_id");
        model.Entity<Attendance>().Property(x => x.EnrollmentId).HasColumnName("enrollment_id");
        model.Entity<Attendance>().Property(x => x.LessonId).HasColumnName("lesson_id");
        model.Entity<Attendance>().Property(x => x.Status).HasColumnName("status");
        model.Entity<Attendance>().HasIndex(x => new { x.EnrollmentId, x.LessonId }).IsUnique();
        model.Entity<Attendance>().HasOne(x => x.Enrollment).WithMany(x => x.Attendances).HasForeignKey(x => x.EnrollmentId);
        model.Entity<Attendance>().HasOne(x => x.Lesson).WithMany(x => x.Attendances).HasForeignKey(x => x.LessonId);
    }
}
