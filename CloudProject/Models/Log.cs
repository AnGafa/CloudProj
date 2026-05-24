using Google.Cloud.Firestore;
using System;
using System.ComponentModel.DataAnnotations;

namespace CloudProject.Models
{
    [FirestoreData]
    public class Log
    {
        [FirestoreProperty]
        [Required]
        public Timestamp DownloadLog { get; set; }

        public DateTime DownloadLogConv
        {
            get { return DownloadLog.ToDateTime(); }
            set { DownloadLog = Google.Cloud.Firestore.Timestamp.FromDateTime(value.ToUniversalTime()); }
        }
    }
}
