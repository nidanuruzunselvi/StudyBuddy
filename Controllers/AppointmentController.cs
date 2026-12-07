using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyBuddy.Data;
using StudyBuddy.Models;

namespace StudyBuddy.Controllers
{
    // Sadece giriş yapmış kullanıcılar randevu işlemlerine erişebilir
    [Authorize]
    public class AppointmentController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AppointmentController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Giriş yapan kullanıcının Id değerini Cookie Claim içinden okur
        private int GetCurrentUserId()
        {
            var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(idClaim, out var userId) ? userId : 0;
        }

        // Öğrencinin aldığı randevuları veya eğitmenin kendisine gelen randevuları listeler
        public async Task<IActionResult> MyAppointments()
        {
            var userId = GetCurrentUserId();
            var role = User.FindFirstValue(ClaimTypes.Role);

            if (role == "Instructor")
            {
                // Eğitmenin kendi profiline ait ders randevularını getirir
                var profile = await _context.InstructorProfiles
                    .FirstOrDefaultAsync(p => p.UserId == userId);

                if (profile == null)
                    return View(new List<Appointment>());

                var instructorAppointments = await _context.Appointments
                    .Include(a => a.Student)
                    .Include(a => a.Course).ThenInclude(c => c!.Subject)
                    .Include(a => a.Schedule)
                    .Include(a => a.MeetingPlaceType)
                    .Where(a => a.Course != null && a.Course.InstructorProfileId == profile.Id)
                    .OrderByDescending(a => a.CreatedAt)
                    .ToListAsync();

                return View(instructorAppointments);
            }

            // Öğrencinin kendi talep ettiği randevuları getirir
            var studentAppointments = await _context.Appointments
                .Include(a => a.Course).ThenInclude(c => c!.Subject)
                .Include(a => a.Course).ThenInclude(c => c!.InstructorProfile).ThenInclude(p => p!.User)
                .Include(a => a.Schedule)
                .Include(a => a.MeetingPlaceType)
                .Include(a => a.Review)
                .Where(a => a.StudentId == userId)
                .OrderByDescending(a => a.CreatedAt)
                .ToListAsync();

            return View(studentAppointments);
        }

        // Randevu talep formunu açar (courseId ve scheduleId dışarıdan seçilmiş olarak gelir)
        [Authorize(Roles = "Student")]
        [HttpGet]
        public async Task<IActionResult> Create(int courseId, int scheduleId)
        {
            var course = await _context.Courses
                .Include(c => c.Subject)
                .Include(c => c.InstructorProfile).ThenInclude(p => p!.User)
                .FirstOrDefaultAsync(c => c.Id == courseId);

            var schedule = await _context.Schedules
                .FirstOrDefaultAsync(s => s.Id == scheduleId && !s.IsBooked);

            if (course == null || schedule == null)
                return NotFound("Ders veya seçilen müsait saat slotu bulunamadı.");

            ViewBag.Course = course;
            ViewBag.Schedule = schedule;
            ViewBag.MeetingPlaces = await _context.MeetingPlaceTypes.ToListAsync();

            var model = new Appointment
            {
                CourseId = course.Id,
                ScheduleId = schedule.Id
            };

            return View(model);
        }

        // Randevu talebini doğrular, ortaokul veli kuralını denetler ve slotu kilitler
        [Authorize(Roles = "Student")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Appointment appointment)
        {
            var studentId = GetCurrentUserId();
            var student = await _context.Users.FindAsync(studentId);
            var schedule = await _context.Schedules.FindAsync(appointment.ScheduleId);
            var course = await _context.Courses.FindAsync(appointment.CourseId);

            if (student == null || schedule == null || course == null)
                return NotFound();

            // Slot başka bir öğrenci tarafından kapıldıysa engeller
            if (schedule.IsBooked)
                ModelState.AddModelError("", "Bu saat slotu az önce başka bir randevu için kilitlendi.");

            // Öğrenci Ortaokul seviyesindeyse veli adı ve iletişim notu zorunludur
            if (string.Equals(student.GradeLevel, "Ortaokul", StringComparison.OrdinalIgnoreCase))
            {
                if (string.IsNullOrWhiteSpace(appointment.ParentName))
                    ModelState.AddModelError(nameof(appointment.ParentName), "Ortaokul öğrencileri için veli adı zorunludur.");

                if (string.IsNullOrWhiteSpace(appointment.ParentContactNote))
                    ModelState.AddModelError(nameof(appointment.ParentContactNote), "Ortaokul öğrencileri için veli iletişim notu zorunludur.");
            }

            // Ders formatı Yüz Yüze veya Her İkisi ise mekan tipi seçimi kontrol edilir
            if (course.DeliveryFormat == "Yüz Yüze" && appointment.MeetingPlaceTypeId == null)
                ModelState.AddModelError(nameof(appointment.MeetingPlaceTypeId), "Yüz yüze ders için buluşma mekan tipi seçmelisiniz.");

            if (!ModelState.IsValid)
            {
                ViewBag.Course = course;
                ViewBag.Schedule = schedule;
                ViewBag.MeetingPlaces = await _context.MeetingPlaceTypes.ToListAsync();
                return View(appointment);
            }

            // Randevu ve slot kilitleme işlemini tek transaction içinde güvenle kaydeder
            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                appointment.StudentId = studentId;
                appointment.Status = "Pending";
                appointment.CreatedAt = DateTime.Now;

                schedule.IsBooked = true;

                _context.Appointments.Add(appointment);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["Success"] = "Randevu talebiniz oluşturuldu ve eğitmen onayına gönderildi.";
                return RedirectToAction(nameof(MyAppointments));
            }
            catch
            {
                await transaction.RollbackAsync();
                ModelState.AddModelError("", "Randevu oluşturulurken bir hata oluştu.");
                ViewBag.Course = course;
                ViewBag.Schedule = schedule;
                ViewBag.MeetingPlaces = await _context.MeetingPlaceTypes.ToListAsync();
                return View(appointment);
            }
        }

        // Eğitmen randevuyu onaylar ve buluşma noktası / online link notunu ekler
        [Authorize(Roles = "Instructor")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id, string? instructorMeetingNote)
        {
            var appointment = await _context.Appointments.FindAsync(id);
            if (appointment == null)
                return NotFound();

            appointment.Status = "Approved";
            appointment.InstructorMeetingNote = string.IsNullOrWhiteSpace(instructorMeetingNote)
                ? "Eğitmen tarafından onaylandı."
                : instructorMeetingNote.Trim();

            await _context.SaveChangesAsync();
            TempData["Success"] = "Randevu onaylandı ve buluşma notu kaydedildi.";
            return RedirectToAction(nameof(MyAppointments));
        }

        // Randevu iptal veya reddedildiğinde slotu transaction içinde tekrar boşa çıkarır
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelOrReject(int id, string newStatus)
        {
            if (newStatus != "Cancelled" && newStatus != "Rejected")
                return BadRequest();

            var appointment = await _context.Appointments
                .Include(a => a.Schedule)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (appointment == null)
                return NotFound();

            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                appointment.Status = newStatus;


                // İptal veya ret durumunda kilitli saat slotu yeniden müsait hale gelir
                if (appointment.Schedule != null)
                {
                    appointment.Schedule.IsBooked = false;
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["Success"] = newStatus == "Cancelled"
                    ? "Randevu iptal edildi ve saat slotu yeniden açıldı."
                    : "Randevu talebi reddedildi ve saat slotu yeniden açıldı.";
            }
            catch
            {
                await transaction.RollbackAsync();
                TempData["Error"] = "İşlem sırasında bir hata oluştu; değişiklikler geri alındı.";
            }

            return RedirectToAction(nameof(MyAppointments));
        }

        // Eğitmen tamamlanan dersi "Completed" yapar ve ders sayacını artırır
        [Authorize(Roles = "Instructor")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Complete(int id)
        {
            var appointment = await _context.Appointments
                .Include(a => a.Course).ThenInclude(c => c!.InstructorProfile)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (appointment == null)
                return NotFound();

            appointment.Status = "Completed";

            if (appointment.Course?.InstructorProfile != null)
            {
                appointment.Course.InstructorProfile.CompletedLessonsCount += 1;
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "Ders tamamlandı olarak işaretlendi.";
            return RedirectToAction(nameof(MyAppointments));
        }
    }
}