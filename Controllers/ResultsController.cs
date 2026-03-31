using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using EduFlow.Models;
using EduFlow.Database;
using Microsoft.EntityFrameworkCore;
using EduFlow.Filters;

namespace EduFlow.Controllers
{
    [EduFlowAuthorize(Roles = "Admin")]
    public class ResultsController : Controller
    {
        private readonly EduFlowDB _context;

        public ResultsController(EduFlowDB context)
        {
            _context = context;
        }


        public async Task<IActionResult> Index()
        {

            ViewBag.Standards = await _context.Standards.ToListAsync();
            return View("../Admin/Results");
        }

        [HttpGet]
        public async Task<IActionResult> GetExamsByStandard(int standardId)
        {

            var exams = await _context.Exams
                .Include(e => e.Course)
                .Where(e => e.Course.StandardId == standardId)
                .Select(e => new { e.Id, e.Title, e.Date, Subject = e.Course.Title })
                .ToListAsync();

            return Json(exams);
        }

        [HttpGet]
        public async Task<IActionResult> GetStudentsByExam(int examId, int standardId)
        {

            var exam = await _context.Exams.Include(e => e.Course).FirstOrDefaultAsync(e => e.Id == examId);
            if (exam == null) return NotFound();

            var studentResults = await _context.Students
                .Where(s => s.StandardId == standardId && s.Status == "Active")
                .Select(s => new {
                    s.Id,
                    s.FullName,
                    s.EnrollmentNumber,
                    MarksObtained = _context.Results
                        .Where(r => r.StudentId == s.Id && r.ExamId == examId)
                        .Select(r => (decimal?)r.MarksObtained)
                        .FirstOrDefault() ?? 0,
                    Remarks = _context.Results
                        .Where(r => r.StudentId == s.Id && r.ExamId == examId)
                        .Select(r => r.Remarks)
                        .FirstOrDefault() ?? "",
                    Grade = _context.Results
                        .Where(r => r.StudentId == s.Id && r.ExamId == examId)
                        .Select(r => r.Grade)
                        .FirstOrDefault() ?? ""
                })
                .ToListAsync();

            return Json(new { maxMarks = exam.MaxMarks, results = studentResults });
        }

        [HttpPost]
        public async Task<IActionResult> SubmitResults([FromBody] ResultSubmission submission)
        {

            if (submission == null || submission.Records == null || !submission.Records.Any())
            {
                return Json(new { success = false, message = "No records provided" });
            }

            try
            {
                foreach (var record in submission.Records)
                {
                    var existing = await _context.Results
                        .FirstOrDefaultAsync(r => r.StudentId == record.StudentId && r.ExamId == submission.ExamId);

                    if (existing != null)
                    {
                        existing.MarksObtained = record.MarksObtained;
                        existing.Grade = record.Grade;
                        existing.Remarks = record.Remarks;
                        existing.ResultDate = DateTime.Now;
                    }
                    else
                    {
                        var result = new ResultModel
                        {
                            ExamId = submission.ExamId,
                            StudentId = record.StudentId,
                            MarksObtained = record.MarksObtained,
                            Grade = record.Grade,
                            Remarks = record.Remarks,
                            ResultDate = DateTime.Now
                        };
                        _context.Results.Add(result);
                    }
                }

                await _context.SaveChangesAsync();
                return Json(new { success = true, message = "Results submitted successfully!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error: " + ex.Message });
            }
        }
    }

    public class ResultSubmission
    {
        public int ExamId { get; set; }
        public List<ResultRecord> Records { get; set; }
    }

    public class ResultRecord
    {
        public int StudentId { get; set; }
        public decimal MarksObtained { get; set; }
        public string? Grade { get; set; }
        public string? Remarks { get; set; }
    }
}
