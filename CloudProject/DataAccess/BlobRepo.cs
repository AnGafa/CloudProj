using Google.Apis.Auth.OAuth2;
using Google.Cloud.Storage.V1;
using System;
using System.IO;
using System.Linq;

namespace CloudProject.DataAccess
{
    public class BlobRepo
    {
        GoogleCredential GoogleCreds;
        StorageClient client;
        public BlobRepo(string project)
        {

            GoogleCreds = GoogleCredential.FromFile(Environment.GetEnvironmentVariable("GOOGLE_APPLICATION_CREDENTIALS"));
            client = StorageClient.Create();
        }

        public bool FileExists(string mName, string bucketName)
        {
            string srtName = mName + ".srt";
            var objects = client.ListObjects(bucketName, Path.GetDirectoryName(mName)).ToArray();
            return objects.Any(x => x.Name == srtName);
        }
    }
}
