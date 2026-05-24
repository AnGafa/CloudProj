using Google.Cloud.Firestore;
using Microsoft.AspNetCore.Identity;

namespace CloudProject.Models
{
    [FirestoreData]
    public class User
    {
        [FirestoreProperty]
        public string Email { get; set; }
    }
}
