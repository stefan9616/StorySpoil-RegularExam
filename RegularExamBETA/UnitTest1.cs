using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using RegularExamBETA.DTO;
using RestSharp;
using RestSharp.Authenticators;
using System.Net;
using System.Reflection.Metadata;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace RegularExamBETA

{
    public class Tests
    {
        private const string BaseUrl = "http://144.91.123.158:100";
        private const string Username = "Stefan12";
        private const string Password = "stefan12";

        private static RestClient client = null;
        //private static string? lastCreatedIdeaId;


        [OneTimeSetUp]
        public async Task Authenticate()
        {
            var loginClient = new RestClient(BaseUrl);
            var loginRequest = new RestRequest("/api/User/Authentication", Method.Post);
            loginRequest.AddJsonBody(new
            {
                username = Username,
                password = Password,
            });
            RestResponse loginResponse = await loginClient.ExecuteAsync(loginRequest);

            Assert.That(loginResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK), "Authentication failed");
            Assert.That(loginResponse.Content, Is.Not.Null.And.Not.Empty, "Authentication response data is null or empty");

            using JsonDocument document = JsonDocument.Parse(loginResponse.Content);
            string token = document.RootElement.GetProperty("accessToken").GetString();

            Assert.That(token, Is.Not.Null.And.Not.Empty, "Access token is null or empty");


            client = new RestClient(new RestClientOptions(BaseUrl)
            {
                Authenticator = new JwtAuthenticator(token)
            });
        }
        [OneTimeTearDown]
        public void DisposeClient()
        {
            client?.Dispose();
        }

        public static string? storyId;

        [Test, Order(1)]
        public async Task CreateStory_ShouldReturnCreatedAndStoreStoryId()
        {
            var request = new RestRequest("/api/Story/Create", Method.Post);

            request.AddJsonBody(new StoryDTO
            {
                Title = "Created story",
                Description = "Some story description",
                Url = ""
            });

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created), response.Content);

            var responseData = JsonConvert.DeserializeObject<JObject>(response.Content);

            Assert.That(responseData?["storyId"], Is.Not.Null);
            storyId = responseData!["storyId"]!.ToString();
            Assert.That(storyId, Is.Not.Empty);

            string actualMessage = responseData["msg"]?.ToString() ?? response.Content ?? string.Empty;
            Assert.That(actualMessage, Does.Contain("Successfully created!"));
        }

        [Test, Order(2)]
        public async Task EditStory_ShouldReturnOkAndSuccessMessage()
        {
            Assert.That(storyId, Is.Not.Null.And.Not.Empty, "storyId is missing");

            var request = new RestRequest($"/api/Story/Edit/{storyId}", Method.Put);

            request.AddJsonBody(new StoryDTO
            {
                Title = "Edited test story",
                Description = "Edited story description.",
                Url = ""
            });

            RestResponse<ApiResponseDTO> response = await client.ExecuteAsync<ApiResponseDTO>(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), response.Content);

            string actualMessage = response.Data?.Msg ?? response.Content ?? string.Empty;
            Assert.That(actualMessage, Does.Contain("Successfully edited"));
        }

        [Test, Order(3)]
        public async Task GetAllStories_ShouldReturnOkAndNonEmptyArray()
        {
            var request = new RestRequest("/api/Story/All", Method.Get);

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), response.Content);
            Assert.That(response.Content, Is.Not.Null.And.Not.Empty);

            var stories = JsonConvert.DeserializeObject<JArray>(response.Content!);

            Assert.That(stories, Is.Not.Null);
            Assert.That(stories, Is.Not.Empty);
        }

        [Test, Order(4)]
        public async Task DeleteStory_ShouldReturnOkAndDeletedMessage()
        {
            Assert.That(storyId, Is.Not.Null.And.Not.Empty, "storyId is missing");

            var request = new RestRequest($"/api/Story/Delete/{storyId}", Method.Delete);

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), response.Content);
            Assert.That(response.Content, Does.Contain("Deleted successfully!"));
        }

        [Test, Order(5)]
        public async Task CreateStoryWithoutRequiredFields_ShouldReturnBadRequest()
        {
            var request = new RestRequest("/api/Story/Create", Method.Post);

            request.AddJsonBody(new StoryDTO
            {
                Title = "",
                Description = "",
                Url = ""
            });

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), response.Content);
        }

        [Test, Order(6)]
        public async Task EditNonExistingStory_ShouldReturnNotFound()
        {
            var nonExistingId = "2350617";
            var request = new RestRequest($"/api/Story/Edit/{nonExistingId}", Method.Put);

            request.AddJsonBody(new StoryDTO
            {
                Title = "Edited non-existing story",
                Description = "Edited story description.",
                Url = ""
            });

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound), response.Content);
            Assert.That(response.Content, Does.Contain("No spoilers..."));
        }

        [Test, Order(7)]
        public async Task DeleteNonExistingStory_ShouldReturnBadRequest()
        {
            var request = new RestRequest("/api/Story/Delete/10120233", Method.Delete);

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), response.Content);
            Assert.That(response.Content, Does.Contain("Unable to delete this story spoiler!"));
        }



    }
}
