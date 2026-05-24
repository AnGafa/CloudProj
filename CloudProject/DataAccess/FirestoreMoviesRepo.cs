using CloudProject.Models;
using Google.Cloud.Firestore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CloudProject.DataAccess
{
    public class FirestoreMoviesRepo
    {
        FirestoreDb db;
        FirestoreUsersRepo _fur;
        public FirestoreMoviesRepo(string project, FirestoreUsersRepo fur)
        {
            db = FirestoreDb.Create(project);
            _fur = fur;
        }

        public async Task AddMovie(Movie m, User u)
        {
            bool userExists = await _fur.CheckIfUserExists(u.Email);
            if (!userExists)
            {
                _fur.AddUser(u);
                userExists = await _fur.CheckIfUserExists(u.Email);
                if (!userExists) throw new Exception("User creation error");
            }
            var id = _fur.GetUser(u.Email);
            await db.Collection($"users/{id.Result}/movies").Document().SetAsync(m);
        }

        public async Task<List<Movie>> GetMovies()
        {
            List<Movie> movies = new List<Movie>();

            var listOfUsers = await _fur.GetUsers();
            foreach (var user in listOfUsers)
            {
                var userId = _fur.GetUser(user.Email);
                var users = await db.Collection($"users/{userId}/movies").GetSnapshotAsync();
                foreach (DocumentSnapshot document in users.Documents)
                {
                    Movie m = document.ConvertTo<Movie>();
                    movies.Add(m);
                }
            }
            return movies;
        }

        public async Task<List<Movie>> GetMovies(UserMovies userMovies)
        {
            List<Movie> movies = new List<Movie>();

            var listOfMovies = await db.Collection($"users/{userMovies.UserId}/movies").GetSnapshotAsync();

            if (listOfMovies.Count == 0) return movies;

            foreach (DocumentSnapshot document in listOfMovies)
            {
                Movie m = document.ConvertTo<Movie>();
                movies.Add(m);
                string movieId = GetMovieId(m.MovieLink, userMovies.UserId).Result;
                m.movieId = movieId;
            }

            return movies;
        }

        public async Task<UserMovies> GetUserMovies(string email)
        {
            UserMovies userMovies = new UserMovies();

            var userId = _fur.GetUser(email);
            userMovies.UserId = userId.Result;
            userMovies.User.Email = email;
            userMovies.Movies = await GetMovies(userMovies);

            return userMovies;
        }
        
        public async Task<string> GetMovieId(string movieLink, string userId)
        {
            QuerySnapshot userQuery = await db.Collection($"users/{userId}/movies").WhereEqualTo("MovieLink", movieLink).GetSnapshotAsync();

            DocumentSnapshot docSnapshot = userQuery.Documents.FirstOrDefault();
            if (docSnapshot != null)
            {
                var id = docSnapshot.Id;
                return id;
            }
            else throw new Exception("oopsie");
        }
    }
}
