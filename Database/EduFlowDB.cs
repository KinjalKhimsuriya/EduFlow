using Microsoft.EntityFrameworkCore;
using EduFlow.Models;

namespace EduFlow.Database
{
    public class EduFlowDB : DbContext
    {
        public EduFlowDB(DbContextOptions<EduFlowDB> options) : base(options)
        {

        }

        public DbSet<AdminModel> Admins { get; set; }
        public DbSet<AssignmentModel> Assignments { get; set; }
        public DbSet<AttendanceModel> Attendances { get; set; }
        public DbSet<CourseModel> Courses { get; set; }
        public DbSet<EnrollmentModel> Enrollments { get; set; }
        public DbSet<ExamModel> Exams { get; set; }
        public DbSet<MaterialModel> Materials { get; set; }
        public DbSet<NotificationModel> Notifications { get; set; }
        public DbSet<PaymentModel> Payments { get; set; }
        public DbSet<ResultModel> Results { get; set; }
        public DbSet<StandardModel> Standards { get; set; }
        public DbSet<StudentModel> Students { get; set; }
        public DbSet<SubmissionModel> Submissions { get; set; }
        public DbSet<UserModel> Users { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // ---------- Enrollment cascade fix ----------
            modelBuilder.Entity<EnrollmentModel>()
                .HasOne(e => e.Student)
                .WithMany()
                .HasForeignKey(e => e.StudentId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<EnrollmentModel>()
                .HasOne(e => e.Course)
                .WithMany()
                .HasForeignKey(e => e.CourseId)
                .OnDelete(DeleteBehavior.Restrict);

            // ---------- Submission cascade fix ----------
            modelBuilder.Entity<SubmissionModel>()
                .HasOne(s => s.Student)
                .WithMany()
                .HasForeignKey(s => s.StudentId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<SubmissionModel>()
                .HasOne(s => s.Assignment)
                .WithMany()
                .HasForeignKey(s => s.AssignmentId)
                .OnDelete(DeleteBehavior.Restrict);

            // ---------- Result cascade fix ----------
            modelBuilder.Entity<ResultModel>()
                .HasOne(r => r.Student)
                .WithMany()
                .HasForeignKey(r => r.StudentId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ResultModel>()
                .HasOne(r => r.Exam)
                .WithMany()
                .HasForeignKey(r => r.ExamId)
                .OnDelete(DeleteBehavior.Restrict);

            // ---------- Decimal precision fix ----------
            modelBuilder.Entity<ResultModel>()
                .Property(r => r.MarksObtained)
                .HasPrecision(10, 2);

            modelBuilder.Entity<SubmissionModel>()
                .Property(s => s.Score)
                .HasPrecision(10, 2);

            base.OnModelCreating(modelBuilder);
        }
    }
}