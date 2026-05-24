using CloudProject.Models;
using Google.Cloud.Firestore;
using Google.Cloud.Firestore.V1;
using System;
using System.Threading.Tasks;

namespace CloudProject.DataAccess
{
    public class FirestoreLogsRepo
    {
        FirestoreDb db;
        FirestoreMoviesRepo _fmr;
        public FirestoreLogsRepo(string project, FirestoreMoviesRepo fmr)
        {
            db = FirestoreDb.Create(project);
            _fmr = fmr;
        }

        public async Task AddLog(Log l, string mLink, string userId, string movieId)
        {
            CollectionReference moviesCollection = db.Collection("users").Document(userId).Collection("movies");
            DocumentReference logsDocument = moviesCollection.Document(movieId).Collection("Logs").Document();
            await logsDocument.SetAsync(l);
        }
    }
}
