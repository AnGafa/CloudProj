using System.Collections.Generic;

namespace CloudProject.Models
{
    public class UserMovies
    {
        public List<Movie> Movies { get; set; }
        public User User { get; set; }
        public string UserId { get; set; }

        public UserMovies()
        {
            this.Movies = new List<Movie>();
            this.User = new User();
            this.UserId = "";
        }
    }
}
