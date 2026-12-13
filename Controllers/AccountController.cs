using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyBuddy.Data;
using StudyBuddy.Models;

namespace StudyBuddy.Controllers
{
    // Handles user registration, login, logout, and access denial operations
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;

        // Initializes the controller with the database context and web hosting environment
        public AccountController(ApplicationDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // Displays the registration page (GET)
        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        // Processes the user registration form submission (POST)
        [HttpPost]
        public async Task<IActionResult> Register(
            AppUser model,
            string? University,
            string? Department,
            string? ClassYear,
            string? Bio,
            string? StrongSubjects,
            string? TeachingFormat,
            IFormFile? StudentDocument)
        {
            // Checks whether the email address is already registered
            if (await _context.Users.AnyAsync(u => u.Email == model.Email))
            {
                ViewBag.Error = "An account with this email address already exists.";
                return View(model);
            }

            if (string.IsNullOrWhiteSpace(model.City) || string.IsNullOrWhiteSpace(model.District))
            {
                ViewBag.Error = "City and district information are required.";
                return View(model);
            }

            // Performs specific validations if the Instructor role is selected
            if (model.Role == "Instructor")
            {
                // Verifies that the email ends with the .edu.tr domain
                if (!model.Email.EndsWith(".edu.tr", StringComparison.OrdinalIgnoreCase))
                {
                    ViewBag.Error = "A university email address ending with .edu.tr is required for university instructor applications.";
                    return View(model);
                }

                // Validates that university, department, and class year fields are not empty
                if (string.IsNullOrWhiteSpace(University) || string.IsNullOrWhiteSpace(Department) || string.IsNullOrWhiteSpace(ClassYear))
                {
                    ViewBag.Error = "University, department, and class year information are required for an instructor application.";
                    return View(model);
                }

                // Ensures that a student certificate file is uploaded
                if (StudentDocument == null || StudentDocument.Length == 0)
                {
                    ViewBag.Error = "A barcoded student certificate obtained from e-Devlet must be uploaded.";
                    return View(model);
                }

                // Keeps instructor accounts in Pending status until an Admin approves them
                model.ApprovalStatus = "Pending";
                model.GradeLevel = null;

                // Saves the new instructor user record to the database
                _context.Users.Add(model);
                await _context.SaveChangesAsync();

                // Saves the document under wwwroot/uploads with a unique file name
                var uploadsFolder = Path.Combine(_env.WebRootPath, "uploads");
                Directory.CreateDirectory(uploadsFolder);

                var uniqueFileName = $"{Guid.NewGuid()}_{Path.GetFileName(StudentDocument.FileName)}";
                var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await StudentDocument.CopyToAsync(stream);
                }

                // Creates and saves the instructor profile details
                var profile = new InstructorProfile
                {
                    UserId = model.Id,
                    University = University,
                    Department = Department,
                    ClassYear = ClassYear,
                    Bio = Bio,
                    StrongSubjects = StrongSubjects,
                    TeachingFormat = string.IsNullOrWhiteSpace(TeachingFormat) ? "Both" : TeachingFormat,
                    StudentDocumentPath = "/uploads/" + uniqueFileName,
                    IsEmailVerified = true
                };

                _context.InstructorProfiles.Add(profile);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Your instructor application has been received. You can log in after your e-Devlet student certificate is approved by an Admin.";
                return RedirectToAction("Login");
            }
            else
            {
                // Approves student registrations automatically
                model.Role = "Student";
                model.ApprovalStatus = "Approved";

                // Validates that a grade level is selected for the student
                if (string.IsNullOrWhiteSpace(model.GradeLevel))
                {
                    ViewBag.Error = "Selecting Middle School or High School is required for student registration.";
                    return View(model);
                }

                // Saves the new student user record to the database
                _context.Users.Add(model);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Your student registration is complete. You can now log in.";
                return RedirectToAction("Login");
            }
        }

        // Displays the login page (GET)
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        // Processes the user login request (POST)
        [HttpPost]
        public async Task<IActionResult> Login(string email, string password)
        {
            // Searches for a user matching the provided email and password
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == email && u.Password == password);

            // Returns an error if no matching user exists
            if (user == null)
            {
                ViewBag.Error = "Invalid email address or password.";
                return View();
            }

            // Prevents login if the account is still awaiting Admin approval
            if (user.ApprovalStatus == "Pending")
            {
                ViewBag.Error = "Your account is still pending Admin approval. You can log in after your student certificate is reviewed.";
                return View();
            }

            // Prevents login and displays the rejection reason if the application is rejected
            if (user.ApprovalStatus == "Rejected")
            {
                ViewBag.Error = $"Your application has been rejected. Reason: {user.RejectionReason ?? "Not specified"}";
                return View();
            }

            // Creates the session cookie claims for the authenticated user
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            // Signs the user in using cookie authentication
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

            // Redirects Admin users to the Admin panel and other users to the home page
            if (user.Role == "Admin")
            {
                return RedirectToAction("Index", "Admin");
            }

            return RedirectToAction("Index", "Home");
        }

        [Authorize(Roles = "Student")]
        [HttpGet]
        public async Task<IActionResult> EditProfile()
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdStr, out int userId))
                return Unauthorized();

            var user = await _context.Users.FindAsync(userId);
            if (user == null)
                return NotFound();

            return View(user);
        }

        [Authorize(Roles = "Student")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProfile(AppUser model)
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdStr, out int userId))
                return Unauthorized();

            var user = await _context.Users.FindAsync(userId);
            if (user == null)
                return NotFound();

            if (string.IsNullOrWhiteSpace(model.FullName) ||
                string.IsNullOrWhiteSpace(model.City) ||
                string.IsNullOrWhiteSpace(model.District) ||
                (model.GradeLevel != "Middle School" && model.GradeLevel != "High School"))
            {
                ViewBag.Error = "Full name, grade level, city, and district are required.";
                model.Email = user.Email;
                return View(model);
            }

            user.FullName = model.FullName.Trim();
            user.GradeLevel = model.GradeLevel;
            user.City = model.City.Trim();
            user.District = model.District.Trim();

            await _context.SaveChangesAsync();

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));

            TempData["Success"] = "Your student profile has been updated.";
            return RedirectToAction(nameof(EditProfile));
        }

        // Signs the current user out and redirects to the home page (POST)
        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }

        // Displays the access denied page for unauthorized requests (GET)
        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}