using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyBuddy.Data;
using StudyBuddy.Models;

namespace StudyBuddy.Controllers
{
    //only logged in users can open appointment pages.
    [Authorize]
    public class AppointmentController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AppointmentController(ApplicationDbContext context)
        {
            _context = context;
        }

        // get current user id from login cookie
        private int GetCurrentUserId()
        {
            var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(idClaim, out var userId) ? userId : 0;
        }

        // show appointments list for student or instructor.
        public async Task<IActionResult> MyAppointments()
        {
            var userId = GetCurrentUserId();
            var role = User.FindFirstValue(ClaimTypes.Role);

            if (role == "Instructor")
            {
                //Find instructor profile of this user
                var profile = await _context.InstructorProfiles
                    .FirstOrDefaultAsync(p => p.UserId == userId);

                if (profile == null)
                    return View(new List<Appointment>());

                //Get appointments for instructor's courses.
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

            //get appointments booked by this student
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

        // open create appointment page with selected course and time slot.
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
                return NotFound("Course or selected free time slot not found.");
            if (schedule.InstructorProfileId != course.InstructorProfileId ||
                (course.DeliveryFormat != "Both" && schedule.Format != course.DeliveryFormat))
            {
                return BadRequest("Selected schedule slot does not match this course.");
            }

            //send course,schedule and meeting places to view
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

        //check form inputs,lock the time slot and save appointment.
        [Authorize(Roles = "Student")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Appointment appointment)
        {
            var studentId = GetCurrentUserId();
            var student = await _context.Users.FindAsync(studentId);
            var schedule = await _context.Schedules.FindAsync(appointment.ScheduleId);
            var course = await _context.Courses
            .Include(c => c.Subject)
            .Include(c => c.InstructorProfile).ThenInclude(p => p!.User)
            .FirstOrDefaultAsync(c => c.Id == appointment.CourseId);

            if (student == null || schedule == null || course == null)
                return NotFound();
            if (schedule.InstructorProfileId != course.InstructorProfileId ||
            (course.DeliveryFormat != "Both" && schedule.Format != course.DeliveryFormat))
            {
                return BadRequest("Selected schedule slot does not match this course.");
            }

            //check if slot is already booked by someone else
            if (schedule.IsBooked)
                ModelState.AddModelError("", "This time slot is already booked.");

            //if student is in middle school, parent info is required
            if (string.Equals(student.GradeLevel, "Middle School", StringComparison.OrdinalIgnoreCase))
            {
                if (string.IsNullOrWhiteSpace(appointment.ParentName))
                    ModelState.AddModelError(nameof(appointment.ParentName), "Parent name is required for middle school students.");

                if (string.IsNullOrWhiteSpace(appointment.ParentContactNote))
                    ModelState.AddModelError(nameof(appointment.ParentContactNote), "Parent contact note is required for middle school students.");
            }

            //check meeting place only when the selected schedule slot is face-to-face
            if (schedule.Format == "Face-to-Face" && appointment.MeetingPlaceTypeId == null)
                ModelState.AddModelError(nameof(appointment.MeetingPlaceTypeId), "Please choose a meeting place for face-to-face lessons.");

            if (!ModelState.IsValid)
            {
                ViewBag.Course = course;
                ViewBag.Schedule = schedule;
                ViewBag.MeetingPlaces = await _context.MeetingPlaceTypes.ToListAsync();
                return View(appointment);
            }

            //use transaction so appointment save and slot lock happen together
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

                TempData["Success"] = "Appointment request sent to the instructor.";
                return RedirectToAction(nameof(MyAppointments));
            }
            catch
            {
                //Undo changes if something goes wrong.
                await transaction.RollbackAsync();
                ModelState.AddModelError("", "Could not create appointment.");
                ViewBag.Course = course;
                ViewBag.Schedule = schedule;
                ViewBag.MeetingPlaces = await _context.MeetingPlaceTypes.ToListAsync();
                return View(appointment);
            }
        }

        //instructor approves appointment and adds meeting place or online link
        [Authorize(Roles = "Instructor")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id, string? instructorMeetingNote)
        {
            if (string.IsNullOrWhiteSpace(instructorMeetingNote))
            {
                TempData["Error"] = "Please enter a meeting location or class link before approving.";
                return RedirectToAction(nameof(MyAppointments));
            }

            var appointment = await _context.Appointments.FindAsync(id);
            if (appointment == null)
                return NotFound();

            appointment.Status = "Approved";
            appointment.InstructorMeetingNote = instructorMeetingNote.Trim();

            await _context.SaveChangesAsync();
            TempData["Success"] = "Appointment approved.";
            return RedirectToAction(nameof(MyAppointments));
        }

        //Cancel or reject appointment and make the time slot free again.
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
            if (appointment.Status == "Completed")
                return BadRequest();

            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                appointment.Status = newStatus;

                //unlock the schedule slot so others can book it
                if (appointment.Schedule != null)
                {
                    appointment.Schedule.IsBooked = false;
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["Success"] = newStatus == "Cancelled"
                    ? "Appointment cancelled and time slot is free again."
                    : "Appointment rejected and time slot is free again.";
            }
            catch
            {
                await transaction.RollbackAsync();
                TempData["Error"] = "Something went wrong, changes were cancelled.";
            }

            return RedirectToAction(nameof(MyAppointments));
        }

        //mark lesson as completed and add 1 to instructor's lesson count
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
            if (appointment.Status != "Approved")
                return RedirectToAction(nameof(MyAppointments));

            appointment.Status = "Completed";

            if (appointment.Course?.InstructorProfile != null)
            {
                appointment.Course.InstructorProfile.CompletedLessonsCount += 1;
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "Lesson marked as completed.";
            return RedirectToAction(nameof(MyAppointments));
        }
    }
}