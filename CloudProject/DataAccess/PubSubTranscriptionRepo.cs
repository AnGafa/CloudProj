using Google.Protobuf;
using Newtonsoft.Json;
using System.Threading.Tasks;
using System;
using Google.Cloud.PubSub.V1;
using CloudProject.Models;

namespace CloudProject.DataAccess
{
    public class PubSubTranscriptionRepo
    {
        TopicName topicName;
        Topic topic;
        public PubSubTranscriptionRepo(string projectId)
        {
            topicName = TopicName.FromProjectTopic(projectId, "transcription");
            if (topicName == null)
            {
                PublisherServiceApiClient publisher = PublisherServiceApiClient.Create();

                try
                {
                    topicName = new TopicName(projectId, "transcription");
                    topic = publisher.CreateTopic(topicName);
                }
                catch (Exception ex)
                {
                    //log
                    throw ex;
                }
            }
        }

        public async Task<string> PushMessage(string mLink, string fileName, string userId, string movieId)
        {

            PublisherClient publisher = await PublisherClient.CreateAsync(topicName);

            objToSend objToSend = new objToSend { mLink = mLink, mName = fileName, mUserId = userId, mMovieId = movieId};

            var pubsubMessage = new PubsubMessage
            {
                // The data is any arbitrary ByteString. Here, we're using text.
                Data = ByteString.CopyFromUtf8(JsonConvert.SerializeObject(objToSend)),
                // The attributes provide metadata in a string-to-string dictionary.
                Attributes =
                {
                    { "priority", "normal" }
                }
            };
            string message = await publisher.PublishAsync(pubsubMessage);
            return message;
        }
    }

    public class objToSend
    {
        public string mLink { get; set; }
        public string mName { get; set; }
        public string mUserId { get; set; }
        public string mMovieId { get; set;}
    }
}
