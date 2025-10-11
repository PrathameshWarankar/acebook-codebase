using AceBookApp.Handler;
using AceBookApp.Models;
using Azure.Identity;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace AceBookApp.Controllers
{
    [AllowAnonymous]
    public class HomeController : Controller
    {

        private readonly AppDbContext _context;
        private readonly IHostEnvironment _host;
        public static Post postData = new Post();
        public static LoggedUser loggedUser = new LoggedUser();
        private static IMemoryCache _memoryCache;
        private readonly IConfiguration _configuration;

        //initializes AppDbContext
        public HomeController(AppDbContext context, IHostEnvironment host, IMemoryCache memoryCache, IConfiguration configuration)
        {
            _context = context;
            _host = host;
            _memoryCache = memoryCache;
            _configuration = configuration;
        }

        //returns view of create account page
        public IActionResult CreateAccount()
        {
            var DOBDate = DateOfBirthController.GetAllDate();
            var DOBMonth = DateOfBirthController.GetAllMonth();
            var DOBYear = DateOfBirthController.GetAllYear();

            var model = new Account();
            model.DateList = new List<SelectListItem>();
            model.MonthList = new List<SelectListItem>();
            model.YearList = new List<SelectListItem>();

            foreach (var date in DOBDate)
            {
                model.DateList.Add(new SelectListItem { Text = date.ToString() });
            }

            foreach (var month in DOBMonth)
            {
                model.MonthList.Add(new SelectListItem { Text = month.ToString() });
            }

            foreach (var year in DOBYear)
            {
                model.YearList.Add(new SelectListItem { Text = year.ToString() });
            }

            return View(model);
        }

        //adds created account's details in database
        [HttpPost]
        public async Task<IActionResult> CreateAccount(Account acc)
        {
            try
            {
                acc.UserId = BitConverter.ToString(SHA256.HashData(Encoding.UTF8.GetBytes(acc.Email.Trim().ToLower()))).Replace("-", "").ToLower().Substring(0, 16);

                if (acc.ProfileImagePath == null && acc.Gender == "Male")
                    acc.ProfileImagePath = "https://" + _configuration["BlobStorageName"] + ".blob.core.windows.net/default-profile-photo/maleProfilePhotoDefault.png";
                else if (acc.ProfileImagePath == null && acc.Gender == "Female")
                    acc.ProfileImagePath = "https://" + _configuration["BlobStorageName"] + ".blob.core.windows.net/default-profile-photo/femaleProfilePhotoDefault.png";

                if (acc.CoverImagePath == null)
                    acc.CoverImagePath = "https://" + _configuration["BlobStorageName"] + ".blob.core.windows.net/default-profile-photo/coverPhotoDefault.png";

                acc.Status = "Offline";

                var passwordHasher = new PasswordHasher<IdentityUser>();
                acc.Password = passwordHasher.HashPassword(null, acc.Password);

                try
                {
                    _context.Accounts.Add(acc);
                    await _context.SaveChangesAsync();
                }
                catch (Exception ex)
                {
                    if (ex.InnerException.Message.Contains("Cannot insert duplicate key"))
                    {
                        return RedirectToAction("Result", "Feed", new Result { isError = true, message = "An account with this email already exists. Please try a different email.", actionItem = "CreateAccount", controllerItem = "Home" });
                    }
                }

                return RedirectToAction("Success", "Home");
            }
            catch (Exception ex)
            {
                return RedirectToAction("Result", "Feed", new Result { isError = true, message = "Something went wrong. Please try again", actionItem = "CreateAccount", controllerItem = "Home" });
            }
        }

        //returns success page
        public IActionResult Success()
        {
            return View();
        }

        //returns login page
        public IActionResult Login()
        {
            return View();
        }

        //checks if logged user is a valid user or not
        [HttpPost]
        public async Task<IActionResult> Login(string email, string password)
        {
            var loggedAccount = await _context.Accounts
                                    .FirstOrDefaultAsync(a => a.Email == email);

            if (loggedAccount != null)
            {
                var passwordHasher = new PasswordHasher<IdentityUser>();
                var result = passwordHasher.VerifyHashedPassword(null, loggedAccount.Password, password);

                if (result == PasswordVerificationResult.Success)
                {
                    loggedAccount.Status = "Online";

                    await _context.SaveChangesAsync();

                    var claims = new List<Claim> {
                                    new Claim(ClaimTypes.Name, email),
                                    new Claim(ClaimTypes.NameIdentifier, loggedAccount.UserId),
                                };

                    loggedUser.UserId = loggedAccount.UserId;

                    var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

                    await HttpContext.SignInAsync(
                            CookieAuthenticationDefaults.AuthenticationScheme,
                            new ClaimsPrincipal(claimsIdentity),
                            new AuthenticationProperties
                            {
                                IsPersistent = false
                            });


                    return RedirectToAction("FeedData", "Feed");
                }
                else
                    return RedirectToAction("Failure", "Home");
            }
            else
                return RedirectToAction("Failure", "Home");
        }

        //returns forget password page
        public IActionResult ForgetPassword()
        {
            return View();
        }

        //returns failure page
        public IActionResult Failure()
        {
            return View();
        }

        public static string SasTokenGenerator(string containerName, string blobName)
        {
            var storageAccountName = "acebookstorage";
            var blobEndpoint = $"https://{storageAccountName}.blob.core.windows.net";

            if (_memoryCache.TryGetValue(containerName + "/" + blobName, out string cachedValue))
            {
                return cachedValue;
            }

            var options = new DefaultAzureCredentialOptions
            {
                ExcludeVisualStudioCredential = false,
                ExcludeAzureCliCredential = false,
                ExcludeManagedIdentityCredential = false,
                Diagnostics =
                        {
                            IsLoggingContentEnabled = true,
                            IsLoggingEnabled = true,
                            LoggedHeaderNames = { "x-ms-request-id" }
                        }
            };

            var credential = new DefaultAzureCredential(options);
            var blobServiceClient = new BlobServiceClient(new Uri(blobEndpoint), credential);

            // --- Cache the User Delegation Key ---
            var delegationKeyCacheKey = "UserDelegationKey";
            UserDelegationKey delegationKey;

            if (!_memoryCache.TryGetValue(delegationKeyCacheKey, out delegationKey))
            {
                var start = DateTimeOffset.UtcNow;
                var end = start.AddHours(2);
                delegationKey = blobServiceClient.GetUserDelegationKey(start, end);

                // Set cache to expire 5 minutes before the key actually expires
                var cacheDuration = delegationKey.SignedExpiresOn - DateTimeOffset.UtcNow - TimeSpan.FromMinutes(5);
                
                if (cacheDuration < TimeSpan.Zero) cacheDuration = TimeSpan.FromMinutes(1);

                _memoryCache.Set(delegationKeyCacheKey, delegationKey, cacheDuration);
            }

            // Get the container and blob client
            var containerClient = blobServiceClient.GetBlobContainerClient(containerName);
            var blobClient = containerClient.GetBlobClient(blobName);

            // Create SAS builder
            var sasBuilder = new BlobSasBuilder
            {
                BlobContainerName = containerName,
                BlobName = blobName,
                Resource = "b", // "b" for blob
                StartsOn = DateTimeOffset.UtcNow.AddMinutes(-5),
                ExpiresOn = DateTimeOffset.UtcNow.AddMinutes(15)
            };

            sasBuilder.SetPermissions(BlobSasPermissions.Read);

            // Generate SAS token
            var sasToken = sasBuilder.ToSasQueryParameters(delegationKey, storageAccountName).ToString();

            _memoryCache.Set(containerName + "/" + blobName, $"{blobClient.Uri}?{sasToken}", TimeSpan.FromMinutes(15));

            // Final URL
            return $"{blobClient.Uri}?{sasToken}";
        }
    }
}
