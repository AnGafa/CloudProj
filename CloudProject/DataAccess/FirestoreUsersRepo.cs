using CloudProject.Models;
using Google.Cloud.Firestore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CloudProject.DataAccess
{
    public class FirestoreUsersRepo
    {
        FirestoreDb db;
        public FirestoreUsersRepo(string project) 
        {
            db = FirestoreDb.Create(project);
        }

        public async void AddUser(User u)
        {
            await db.Collection("users").Document().SetAsync(u);
        }

        public async Task<List<User>> GetUsers()
        {
            List<User> users = new List<User>();
            QuerySnapshot snapshot = await db.Collection("users").GetSnapshotAsync();
            foreach (DocumentSnapshot document in snapshot.Documents)
            {
                User u = document.ConvertTo<User>();
                users.Add(u);
            }
            return users;
        }

        public async Task<bool> CheckIfUserExists(string email)
        {
            QuerySnapshot userQuery = await db.Collection("users").WhereEqualTo("Email", email).GetSnapshotAsync();

            DocumentSnapshot docSnapshot = userQuery.Documents.FirstOrDefault();
            if (docSnapshot != null)
                return true;
            else
                return false;
        }

        public async Task<string> GetUser(string email)
        {
            QuerySnapshot userQuery = await db.Collection("users").WhereEqualTo("Email", email).GetSnapshotAsync();

            DocumentSnapshot docSnapshot = userQuery.Documents.FirstOrDefault();
            if (docSnapshot != null)
            {
                var id = docSnapshot.Id;
                return id;
            }
            else throw new Exception("User not added yet");
        }
    }
}
