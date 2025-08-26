using IVY.Helpers;
using IVY.Models;
using IVYFashionStore.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using Microsoft.AspNetCore.Hosting;
using System.IO;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace IVY.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IWebHostEnvironment _hostEnvironment;
        private readonly string connectionString = "Data Source=NTUZUMA\\SQLEXPRESS;Initial Catalog=IVYdatabse;Integrated Security=True;TrustServerCertificate=True;";

        // Cart session key constant
        private const string CartSessionKey = "Cart";

        // ✅ Single constructor
        public HomeController(ILogger<HomeController> logger, IWebHostEnvironment hostEnvironment)
        {
            _logger = logger;
            _hostEnvironment = hostEnvironment;
        }

        // ---------------- Session Helpers for Cart ----------------
        private List<CartItem> GetCartFromSession()
        {
            var cart = HttpContext.Session.GetObject<List<CartItem>>(CartSessionKey);
            return cart ?? new List<CartItem>();
        }

        private void SaveCartToSession(List<CartItem> cart)
        {
            HttpContext.Session.SetObject(CartSessionKey, cart);
        }
        public ActionResult About()
        {
            return View();
        }

        // ---------------- Admin View ----------------
        [Authorize] // Add this to ensure only authenticated users can access
        public IActionResult AdminView()
        {
            // Check if user is admin (you might want to store this in your database)
            if (User.Identity.Name != "IvyAdmin@gmail.com") // Replace with your admin email or database check
            {
                return RedirectToAction("Index");
            }

            List<GalleryItem> items = new List<GalleryItem>();

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string query = "SELECT * FROM GalleryItems";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        items.Add(new GalleryItem
                        {
                            Id = Convert.ToInt32(reader["Id"]),
                            Name = reader["Name"].ToString(),
                            Price = Convert.ToDecimal(reader["Price"]),
                            Color = reader["Color"].ToString(),
                            Quantity = Convert.ToInt32(reader["Quantity"]),
                            ImageUrl = reader["ImageUrl"].ToString(),
                            Category = reader["Category"].ToString(),
                            Gender = reader["Gender"].ToString()
                        });
                    }
                }
            }

            return View("AdminView", items);
        }

        public IActionResult Index() => View();

        // ---------------- Protected Gallery Actions ----------------
        public IActionResult Gallery()
        {
            if (!User.Identity.IsAuthenticated)
            {
                return RedirectToAction("UserLogin");
            }
            return LoadGenderItems("Men", "Gallery");
        }

        public IActionResult Woman()
        {
            if (!User.Identity.IsAuthenticated)
            {
                return RedirectToAction("UserLogin");
            }
            return LoadGenderItems("Woman", "Woman");
        }

        private IActionResult LoadGenderItems(string gender, string viewName)
        {
            List<GalleryItem> items = new List<GalleryItem>();

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string query = "SELECT * FROM GalleryItems WHERE Gender = @Gender";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Gender", gender);

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            items.Add(new GalleryItem
                            {
                                Id = Convert.ToInt32(reader["Id"]),
                                Name = reader["Name"].ToString(),
                                Price = Convert.ToDecimal(reader["Price"]),
                                Color = reader["Color"].ToString(),
                                Quantity = Convert.ToInt32(reader["Quantity"]),
                                ImageUrl = reader["ImageUrl"].ToString(),
                                Category = reader["Category"].ToString(),
                                Gender = reader["Gender"].ToString()
                            });
                        }
                    }
                }
            }

            return View(viewName, items);
        }

        // ---------------- CART Actions ----------------
        [HttpPost] public IActionResult AddToCart(int id) { if (!User.Identity.IsAuthenticated) { TempData["Error"] = "You must log in to add items to your cart."; return RedirectToAction("UserLogin"); } GalleryItem item = null; using (SqlConnection conn = new SqlConnection(connectionString)) { conn.Open(); string selectQuery = "SELECT * FROM GalleryItems WHERE Id = @Id"; using (SqlCommand cmd = new SqlCommand(selectQuery, conn)) { cmd.Parameters.AddWithValue("@Id", id); using (SqlDataReader reader = cmd.ExecuteReader()) { if (reader.Read()) { item = new GalleryItem { Id = Convert.ToInt32(reader["Id"]), Name = reader["Name"].ToString(), Price = Convert.ToDecimal(reader["Price"]), Color = reader["Color"].ToString(), Quantity = 1, ImageUrl = reader["ImageUrl"].ToString(), Category = reader["Category"].ToString() }; } } } } if (item != null) { var cart = GetCartFromSession(); var existing = cart.FirstOrDefault(c => c.ProductId == item.Id); if (existing != null) existing.Quantity += 1; else cart.Add(new CartItem { ProductId = item.Id, Name = item.Name, Price = item.Price, Color = item.Color, Quantity = 1, ImageUrl = item.ImageUrl, Category = item.Category, AddedAt = DateTime.Now }); SaveCartToSession(cart); TempData["CartMessage"] = $"\"{item.Name}\" has been added to your cart."; } return RedirectToAction("Gallery"); }
        public IActionResult Cart() { if (!User.Identity.IsAuthenticated) { return RedirectToAction("UserLogin"); } return View(GetCartFromSession()); }
        [HttpPost] public IActionResult DeleteFromCart(int productId) { var cart = GetCartFromSession(); var item = cart.FirstOrDefault(c => c.ProductId == productId); if (item != null) cart.Remove(item); SaveCartToSession(cart); return RedirectToAction("Cart"); }
        [HttpPost] public IActionResult IncreaseQuantity(int productId) { var cart = GetCartFromSession(); var item = cart.FirstOrDefault(c => c.ProductId == productId); if (item != null) item.Quantity++; SaveCartToSession(cart); return RedirectToAction("Cart"); }
        [HttpPost] public IActionResult DecreaseQuantity(int productId) { var cart = GetCartFromSession(); var item = cart.FirstOrDefault(c => c.ProductId == productId); if (item != null) { if (item.Quantity > 1) item.Quantity--; else cart.Remove(item); SaveCartToSession(cart); } return RedirectToAction("Cart"); }

        // ---------------- AUTHENTICATION ----------------
        // Register POST

        public IActionResult UserRegister() { return View(); }

        [HttpPost]
        public IActionResult UserRegister(UserRegistration user)
        {
            if (ModelState.IsValid)
            {
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();

                    // Step 1: Check if email already exists
                    string checkQuery = "SELECT COUNT(*) FROM UserRegistration WHERE Email = @Email";
                    SqlCommand checkCmd = new SqlCommand(checkQuery, con);
                    checkCmd.Parameters.AddWithValue("@Email", user.Email);

                    int emailExists = (int)checkCmd.ExecuteScalar();

                    if (emailExists > 0)
                    {
                        // Email already exists
                        ViewBag.Message = "Email already exists. Please use a different email.";
                        return View(user);
                    }

                    // Step 2: Insert new user if email is unique
                    string insertQuery = "INSERT INTO UserRegistration (FullName, Email, Password) VALUES (@FullName, @Email, @Password)";
                    SqlCommand cmd = new SqlCommand(insertQuery, con);
                    cmd.Parameters.AddWithValue("@FullName", user.FullName);
                    cmd.Parameters.AddWithValue("@Email", user.Email);
                    cmd.Parameters.AddWithValue("@Password", user.Password); // ⚠️ Store hashed password in production!

                    cmd.ExecuteNonQuery();
                    con.Close();
                }

                ViewBag.Message = "Registration Successful!";
                return RedirectToAction("UserLogin");
            }

            return View(user);
        }

        // Login GET
        public IActionResult UserLogin()
        {
            return View();
        }

        // Login POST
        // Login POST
        [HttpPost]
        public async Task<IActionResult> UserLogin(UserRegistration user)
        {
            using (SqlConnection con = new SqlConnection(connectionString))
            {
                string query = "SELECT Role FROM UserRegistration WHERE Email=@Email AND Password=@Password";
                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@Email", user.Email);
                cmd.Parameters.AddWithValue("@Password", user.Password);

                con.Open();
                var roleObj = cmd.ExecuteScalar();
                con.Close();

                if (roleObj != null)
                {
                    string role = roleObj.ToString();

                    // Create authentication claims
                    var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, user.Email),
                new Claim(ClaimTypes.Role, role) // Add role claim
            };

                    var claimsIdentity = new ClaimsIdentity(
                        claims, CookieAuthenticationDefaults.AuthenticationScheme);

                    var authProperties = new AuthenticationProperties
                    {
                        //ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(30)
                    };

                    await HttpContext.SignInAsync(
                        CookieAuthenticationDefaults.AuthenticationScheme,
                        new ClaimsPrincipal(claimsIdentity),
                        authProperties);

                    // Redirect based on role
                    if (role == "Admin")
                    {
                        return RedirectToAction("AdminView"); // Admin window
                    }
                    else
                    {
                        return RedirectToAction("Index"); // Normal user homepage
                    }
                }
                else
                {
                    ViewBag.Message = "Invalid Login Try Again";
                }
            }
            return View(user);
        }

        public async Task<IActionResult> Logout()
        {
            // Clear cart session
            HttpContext.Session.Remove(CartSessionKey);

            // Sign out authentication
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index");
        }

        // ---------------- Standard MVC methods ----------------
        public IActionResult Privacy() => View();

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        // ---------------- CREATE (Insert) ----------------
        [HttpPost]
        public IActionResult CreateItem(GalleryItem item, IFormFile ImageFile)
        {
            if (item == null) return BadRequest();

            // Handle file upload
            if (ImageFile != null && ImageFile.Length > 0)
            {
                var uploadsFolder = Path.Combine(_hostEnvironment.WebRootPath, "images");

                // Create directory if it doesn't exist
                if (!Directory.Exists(uploadsFolder))
                {
                    Directory.CreateDirectory(uploadsFolder);
                }

                // Generate unique filename
                var uniqueFileName = Guid.NewGuid().ToString() + "_" + ImageFile.FileName;
                var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                // Save the file
                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    ImageFile.CopyTo(fileStream);
                }

                // Set the image URL
                item.ImageUrl = "/images/" + uniqueFileName;
            }
            else
            {
                // Handle case where no file was uploaded
                ModelState.AddModelError("ImageFile", "Please select an image file");
                return View("AdminView", GetGalleryItems());
            }

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string insertQuery = @"INSERT INTO GalleryItems 
            (Name, Price, Color, Quantity, ImageUrl, Category, Gender) 
            VALUES (@Name, @Price, @Color, @Quantity, @ImageUrl, @Category, @Gender)";

                using (SqlCommand cmd = new SqlCommand(insertQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@Name", item.Name);
                    cmd.Parameters.AddWithValue("@Price", item.Price);
                    cmd.Parameters.AddWithValue("@Color", item.Color);
                    cmd.Parameters.AddWithValue("@Quantity", item.Quantity);
                    cmd.Parameters.AddWithValue("@ImageUrl", item.ImageUrl);
                    cmd.Parameters.AddWithValue("@Category", item.Category);
                    cmd.Parameters.AddWithValue("@Gender", item.Gender);

                    cmd.ExecuteNonQuery();
                }
            }

            return RedirectToAction("AdminView");
        }

        // Helper method to get gallery items
        private List<GalleryItem> GetGalleryItems()
        {
            List<GalleryItem> items = new List<GalleryItem>();

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string query = "SELECT * FROM GalleryItems";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        items.Add(new GalleryItem
                        {
                            Id = Convert.ToInt32(reader["Id"]),
                            Name = reader["Name"].ToString(),
                            Price = Convert.ToDecimal(reader["Price"]),
                            Color = reader["Color"].ToString(),
                            Quantity = Convert.ToInt32(reader["Quantity"]),
                            ImageUrl = reader["ImageUrl"].ToString(),
                            Category = reader["Category"].ToString(),
                            Gender = reader["Gender"].ToString()
                        });
                    }
                }
            }

            return items;
        }

        // ---------------- EDIT (Update) ----------------
        [HttpPost]
        public IActionResult EditItem(GalleryItem item)
        {
            if (item == null || item.Id == 0) return BadRequest();

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string updateQuery = @"UPDATE GalleryItems 
            SET Name = @Name, Price = @Price, Color = @Color, Quantity = @Quantity, 
                ImageUrl = @ImageUrl, Category = @Category, Gender = @Gender 
            WHERE Id = @Id";

                using (SqlCommand cmd = new SqlCommand(updateQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@Id", item.Id);
                    cmd.Parameters.AddWithValue("@Name", item.Name);
                    cmd.Parameters.AddWithValue("@Price", item.Price);
                    cmd.Parameters.AddWithValue("@Color", item.Color);
                    cmd.Parameters.AddWithValue("@Quantity", item.Quantity);
                    cmd.Parameters.AddWithValue("@ImageUrl", item.ImageUrl);
                    cmd.Parameters.AddWithValue("@Category", item.Category);
                    cmd.Parameters.AddWithValue("@Gender", item.Gender);

                    cmd.ExecuteNonQuery();
                }
            }

            return RedirectToAction("AdminView");
        }

        // ---------------- DELETE ----------------
        public IActionResult Delete(int id)
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string deleteQuery = "DELETE FROM GalleryItems WHERE Id = @Id";

                using (SqlCommand cmd = new SqlCommand(deleteQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@Id", id);
                    cmd.ExecuteNonQuery();
                }
            }

            return RedirectToAction("AdminView");
        }

        // ---------------- PAYMENT VIEW ----------------
        [HttpGet]
        public IActionResult Payment()
        {
            if (!User.Identity.IsAuthenticated)
            {
                return RedirectToAction("UserLogin");
            }

            var cart = GetCartFromSession();
            if (!cart.Any()) return RedirectToAction("Cart");

            return View(cart);
        }

        public IActionResult PaymentCancelled()
        {
            return View();
        }

        [HttpPost, IgnoreAntiforgeryToken]
        public IActionResult PayFastNotify()
        {
            Response.StatusCode = 200;
            Response.Headers.Add("X-Content-Type-Options", "nosniff");
            return Content("OK");
        }
    }
}