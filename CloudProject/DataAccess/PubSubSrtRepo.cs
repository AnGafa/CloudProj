using Google.Cloud.PubSub.V1;
using Google.Protobuf;
using Newtonsoft.Json;
using System.Threading.Tasks;
using System;
using CloudProject.Models;
using Google.Cloud.Storage.V1;
using System.IO;

namespace CloudProject.DataAccess
{
    public class PubSubSrtRepo
    {
        TopicName topicName;
        Topic topic;
        public PubSubSrtRepo(string projectId)
        {
            topicName = TopicName.FromProjectTopic(projectId, "srtConversion");
            if (topicName == null)
            {
                PublisherServiceApiClient publisher = PublisherServiceApiClient.Create();

                try
                {
                    topicName = new TopicName(projectId, "srtConversion");
                    topic = publisher.CreateTopic(topicName);
                }
                catch (Exception ex)
                {
                    //log
                    throw ex;
                }
            }
        }

        public async Task<string> PushSrtMessage(string mName)
        {
            PublisherClient publisher = await PublisherClient.CreateAsync(topicName);

            objToSend objToSend = new objToSend { mName = mName };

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

    public class srtObjToSend
    {
        public string mName { get; set; }
    }
}
