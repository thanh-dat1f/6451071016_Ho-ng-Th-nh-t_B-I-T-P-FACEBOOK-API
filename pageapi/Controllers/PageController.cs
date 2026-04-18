using Microsoft.AspNetCore.Mvc;
using pageapi.Models;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace pageapi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PageController : ControllerBase
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;
        private readonly string _accessToken;
        private readonly string _pageId;
        private const string GraphApiBaseUrl = "https://graph.facebook.com/v20.0";

        public PageController(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _configuration = configuration;
            _accessToken = _configuration["Facebook:PageAccessToken"] ?? throw new ArgumentNullException("Facebook:PageAccessToken is not configured.");
            _pageId = _configuration["Facebook:PageId"] ?? throw new ArgumentNullException("Facebook:PageId is not configured.");
        }

        // GET /api/page/me/accounts (Dùng để lấy danh sách Page và chọn ra pageId)
        [HttpGet("me/accounts")]
        public async Task<IActionResult> GetMyAccounts()
        {
            var url = $"{GraphApiBaseUrl}/me/accounts?access_token={_accessToken}";
            return await SendRequestAsync(HttpMethod.Get, url);
        }

        // GET /api/page
        [HttpGet]
        public async Task<IActionResult> GetPageDetails()
        {
            // Dùng _pageId từ appsettings
            var url = $"{GraphApiBaseUrl}/{_pageId}?fields=id,name,about,category,followers_count,fan_count&access_token={_accessToken}";
            return await SendRequestAsync(HttpMethod.Get, url);
        }

        // GET /api/page/posts
        [HttpGet("posts")]
        public async Task<IActionResult> GetPagePosts()
        {
            // Sử dụng /feed thay vì /posts để lấy ra được toàn bộ bài viết trên tường (kể cả do account cá nhân đăng lên page)
            var url = $"{GraphApiBaseUrl}/{_pageId}/feed?access_token={_accessToken}";
            return await SendRequestAsync(HttpMethod.Get, url);
        }

        // POST /api/page/posts
        [HttpPost("posts")]
        public async Task<IActionResult> CreatePost([FromBody] PostRequest request)
        {
            var url = $"{GraphApiBaseUrl}/{_pageId}/feed";
            var content = new FormUrlEncodedContent(new[]
            {
                new KeyValuePair<string, string>("message", request.Message),
                new KeyValuePair<string, string>("access_token", _accessToken)
            });

            var response = await _httpClient.PostAsync(url, content);
            var responseString = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                return Ok(JsonNode.Parse(responseString));
            }
            
            return StatusCode((int)response.StatusCode, JsonNode.Parse(responseString));
        }

        // DELETE /api/page/post/{postId}
        [HttpDelete("post/{postId}")]
        public async Task<IActionResult> DeletePost(string postId)
        {
            var url = $"{GraphApiBaseUrl}/{postId}?access_token={_accessToken}";
            return await SendRequestAsync(HttpMethod.Delete, url);
        }

        // GET /api/page/post/{postId}/comments
        [HttpGet("post/{postId}/comments")]
        public async Task<IActionResult> GetPostComments(string postId)
        {
            var url = $"{GraphApiBaseUrl}/{postId}/comments?access_token={_accessToken}";
            return await SendRequestAsync(HttpMethod.Get, url);
        }

        // GET /api/page/post/{postId}/likes
        [HttpGet("post/{postId}/likes")]
        public async Task<IActionResult> GetPostLikes(string postId)
        {
            var url = $"{GraphApiBaseUrl}/{postId}/likes?access_token={_accessToken}";
            return await SendRequestAsync(HttpMethod.Get, url);
        }

        // GET /api/page/insights
        [HttpGet("insights")]
        public async Task<IActionResult> GetPageInsights()
        {
            // Bắt buộc phải có 'metric'. Dùng page_views_total vì page_impressions có thể yêu cầu Page >100 likes.
            var url = $"{GraphApiBaseUrl}/{_pageId}/insights?metric=page_views_total&period=day&access_token={_accessToken}";
            return await SendRequestAsync(HttpMethod.Get, url);
        }

        private async Task<IActionResult> SendRequestAsync(HttpMethod method, string url)
        {
            var request = new HttpRequestMessage(method, url);
            var response = await _httpClient.SendAsync(request);
            var responseString = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                if (string.IsNullOrWhiteSpace(responseString))
                {
                    return Ok();
                }
                return Ok(JsonNode.Parse(responseString));
            }

            if (!string.IsNullOrWhiteSpace(responseString))
            {
                 return StatusCode((int)response.StatusCode, JsonNode.Parse(responseString));
            }

            return StatusCode((int)response.StatusCode);
        }
    }
}
