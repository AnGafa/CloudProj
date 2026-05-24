using CloudProject.DataAccess;
using CloudProject.Models;
using Google.Cloud.Storage.V1;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Razor.Language;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System;
using System.Linq;
using System.Net;
using System.Security.Claims;
using System.Threading.Tasks;

namespace CloudProject.Controllers
{
    public class MoviesController : Controller
    {
        FirestoreUsersRepo _fur;
        FirestoreMoviesRepo _fmr;
        FirestoreLogsRepo _flr;
        PubSubTranscriptionRepo _pstr;
        PubSubSrtRepo _pssr;
        BlobRepo _blob;
        ILogger<MoviesController> _logger;
        public MoviesController(FirestoreUsersRepo fur, FirestoreMoviesRepo fmr, FirestoreLogsRepo flr, PubSubTranscriptionRepo pstr, PubSubSrtRepo pssr, BlobRepo blob, ILogger<MoviesController> logger)
        {
            _fur = fur;
            _fmr = fmr;
            _flr = flr;
            _pstr = pstr;
            _pssr = pssr;
            _blob = blob;
            _logger = logger;
        }

        //public async Task<IActionResult> Index()
        //{
        //    var movies = await _fmr.GetMovies();
        //    return View(movies);
        //}

        [Authorize]
        public async Task<IActionResult> Index()
        {
            var email = GetUserEmailAsync();
            UserMovies userMovies = await _fmr.GetUserMovies(email.Result);
            var enumerable = new[] { userMovies };

            return View(enumerable);
        }

        [HttpGet]
        public IActionResult Create()
        { return View(); }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> Create(Movie m, IFormFile image, IFormFile vid, [FromServices] IConfiguration config)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    string bucketName = config["bucket"].ToString();

                    if (image != null)
                    {
                        var storage = StorageClient.Create();
                        using var fileStream = image.OpenReadStream();

                        //_logger.LogInformation($"File {image.FileName} is about to be uploaded");

                        string imageFilename = Guid.NewGuid().ToString() + System.IO.Path.GetExtension(image.FileName);
                        //_logger.LogInformation($"File {file.FileName} has been renamed to {newFilename}");

                        storage.UploadObject(bucketName, imageFilename, null, fileStream);
                        //_logger.LogInformation($"File {file.FileName} with new filename {newFilename} has been uploaded successfully");

                        m.ImageLink = $"https://storage.googleapis.com/{bucketName}/{imageFilename}";
                        //_logger.LogInformation($"File {file.FileName} with new filename {newFilename} can be found here {b.Link}");
                    }

                    if (vid != null)
                    {
                        var storage = StorageClient.Create();
                        using var fileStream = vid.OpenReadStream();

                        //_logger.LogInformation($"File {image.FileName} is about to be uploaded");

                        string movieFilename = Guid.NewGuid().ToString() + System.IO.Path.GetExtension(vid.FileName);
                        //_logger.LogInformation($"File {file.FileName} has been renamed to {newFilename}");

                        storage.UploadObject(bucketName, movieFilename, null, fileStream);
                        //_logger.LogInformation($"File {file.FileName} with new filename {newFilename} has been uploaded successfully");

                        m.MovieLink = $"https://storage.googleapis.com/{bucketName}/{movieFilename}";
                        //_logger.LogInformation($"File {file.FileName} with new filename {newFilename} can be found here {b.Link}");
                    }

                    //_logger.LogInformation($"Book with {b.Isbn} will be save to db");

                    DateTime date = DateTime.Now;
                    m.Date = Google.Cloud.Firestore.Timestamp.FromDateTime(date.ToUniversalTime());

                    m.Status = false;

                    var email = GetUserEmailAsync();
                    User user = new User { Email = email.Result };

                    await _fmr.AddMovie(m, user);

                    // _logger.LogInformation($"Book with {b.Isbn} was saved to db");
                    TempData["success"] = "Movie added";
                }
                catch (Exception ex)
                {
                    //_logger.LogError(e, $"{User.Identity.Name} had an error while uploading a file");
                    TempData["error"] = "Movie creation failed";
                }
            }
            else
            {
                string jsonWarnings = JsonConvert.SerializeObject(ModelState.Values);
                //_logger.LogWarning($"Validation errors: {jsonWarnings}");
            }
            return View();
        }

        public async Task<ActionResult> DownloadMovieAsync(string movieLink, string userId, string movieId)
        {
            Log l = new Log();

            DateTime date = DateTime.Now;
            l.DownloadLog = Google.Cloud.Firestore.Timestamp.FromDateTime(date.ToUniversalTime());

            await _flr.AddLog(l, movieLink, userId, movieId);
            return Redirect(movieLink);
        }

        public async Task<ActionResult> convertSrt(string movieName, [FromServices] IConfiguration config)
        {
            string bucket = config["bucket"].ToString();

            var doesSrtExist = _blob.FileExists(movieName, bucket);

            if(doesSrtExist) 
            {
                string srtLink = $"https://storage.googleapis.com/{bucket}/{movieName}.srt";

                WebClient client = new WebClient();
                byte[] srtData = client.DownloadData(srtLink);

                // Set the Content-Disposition header to force download
                string fileName = movieName+".srt";
                Response.Headers.Add("Content-Disposition", "attachment; filename=\"" + fileName + "\"");

                // Return the SRT file as a FileResult
                return File(srtData, "application/octet-stream");
            }
            else 
            {
                try
                {
                    await _pssr.PushSrtMessage(movieName);

                    TempData["success"] = "SRT file generated";
                }
                catch
                {
                    TempData["error"] = "SRT conversion failed";
                }

                return RedirectToAction("Index");
            }
        }

        public async Task<ActionResult> TranscribeMovie(string movieLink, string movieName, string userId, string movieId)
        {
            _logger.LogInformation($"Movie {movieName} is about to be transcribed");
            try 
            {
                await _pstr.PushMessage(movieLink, movieName, userId, movieId);

                _logger.LogInformation($"Movie {movieName} was pushed to pubsub queue");
                TempData["success"] = "Movie transcribed";
            }
            catch(Exception ex)
            {
                _logger.LogError($"Pushing Movie {movieName} to pubsub queue failed");
                _logger.LogWarning($"Exception: {ex.Message}, variables; movielink: {movieLink}, movieName: {movieName}, userId: {userId}, movieId: {movieId}");

                TempData["error"] = "Movie transcription failed";
            }
            //stay on the same page
            return RedirectToAction("Index");
        }

        private async Task<string> GetUserEmailAsync()
        {
            var identity = HttpContext.User.Identity as ClaimsIdentity;
            var email = identity?.Claims.ToList()[4].Value;

            //var email = identity?.FindFirst("name")?.Value;

            return email;
        }
    }
}
