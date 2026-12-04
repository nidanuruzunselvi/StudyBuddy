using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyBuddy.Data;
using StudyBuddy.Models;

namespace StudyBuddy.Controllers
{
    [Authorize(Roles = "Instructor")]
    public class ScheduleController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ScheduleController(ApplicationDbContext context)
        {
            _context = context;
        }

        private async Task<InstructorProfile?> GetCurrentInstructorProfileAsync()
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdStr, out int userId))
                return null;

            return await _context.InstructorProfiles
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.UserId == userId);
        }

        public async Task<IActionResult> Index()
        {
            var profile = await GetCurrentInstructorProfileAsync();
            if (profile == null)
            {
                TempData["Error"] = "Önce eğitmen profilini oluşturman gerekiyor.";
                return RedirectToAction("EditProfile", "Course");
            }

            ViewBag.IsApproved = profile.User?.ApprovalStatus == "Approved";

            var schedules = await _context.Schedules
                .Where(s => s.InstructorProfileId == profile.Id)
                .OrderBy(s => s.AvailableDate)
                .ThenBy(s => s.StartTime)
                .ToListAsync();

            return View(schedules);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(DateTime availableDate, string startTime, string endTime, string format)
        {
            var profile = await GetCurrentInstructorProfileAsync();
            if (profile == null || profile.User?.ApprovalStatus != "Approved")
            {
                TempData["Error"] = "Müsaitlik eklemek için hesabının admin tarafından onaylanması gerekiyor.";
                return RedirectToAction(nameof(Index));
            }

            if (availableDate.Date < DateTime.Today || string.IsNullOrWhiteSpace(startTime) || string.IsNullOrWhiteSpace(endTime))
            {
                TempData["Error"] = "Lütfen geçerli bir tarih ve saat aralığı gir.";
                return RedirectToAction(nameof(Index));
            }

            var schedule = new Schedule
            {
                InstructorProfileId = profile.Id,
                AvailableDate = availableDate.Date,
                StartTime = startTime,
                EndTime = endTime,
                Format = string.IsNullOrWhiteSpace(format) ? "Online" : format,
                IsBooked = false
            };

            _context.Schedules.Add(schedule);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Müsaitlik slotu eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var profile = await GetCurrentInstructorProfileAsync();
            if (profile == null)
                return Unauthorized();

            var schedule = await _context.Schedules
                .FirstOrDefaultAsync(s => s.Id == id && s.InstructorProfileId == profile.Id);

            if (schedule == null)
                return NotFound();

            if (schedule.IsBooked)
            {
                TempData["Error"] = "Randevu alınmış bir saat slotunu silemezsin.";
                return RedirectToAction(nameof(Index));
            }

            _context.Schedules.Remove(schedule);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Müsaitlik slotu silindi.";
            return RedirectToAction(nameof(Index));
        }
    }
}