using Google.Cloud.Firestore;
using System;
using System.ComponentModel.DataAnnotations;

namespace CloudProject.Models
{
    [FirestoreData]
    public class Movie
    {
        [FirestoreProperty]
        [Required]
        public string Name { get; set; }

        [FirestoreProperty]
        public Timestamp Date { get; set; }

        [FirestoreProperty]
        public string ImageLink { get; set; }

        [FirestoreProperty]
        public string MovieLink { get; set; }

        [FirestoreProperty]
        public bool Status { get; set; }

        public string movieId { get; set; }

        public DateTime DateConv
        {
            get { return Date.ToDateTime(); }
            set { Date = Google.Cloud.Firestore.Timestamp.FromDateTime(value.ToUniversalTime()); }
        }
    }
}
