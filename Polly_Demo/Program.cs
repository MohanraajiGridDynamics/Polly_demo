using System;
using System.Net.Http;
using System.Threading.Tasks;
using Polly;
using Polly.Retry;

public class Program
{
    public static async Task Main(string[] args)
    {
        // 1. Define the Retry Policy
        // This policy will handle HttpRequestException, wait 2 seconds, and retry up to 3 times.
        AsyncRetryPolicy<HttpResponseMessage> retryPolicy = Policy
            .Handle<HttpRequestException>() // Specify which exception to handle
            .OrResult<HttpResponseMessage>(r => !r.IsSuccessStatusCode) // Also retry on bad HTTP status codes (like 500)
            .WaitAndRetryAsync(3, retryAttempt => 
            {
                // This is the function that determines the wait time
                TimeSpan timeToWait = TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)); // Exponential backoff: 2s, 4s, 8s
                Console.WriteLine($"Request failed. Waiting {timeToWait.TotalSeconds} seconds before retry #{retryAttempt}...");
                return timeToWait;
            });

        // An HttpClient to make requests
        var client = new HttpClient();

        Console.WriteLine("Attempting to call a possibly failing API...");

        try
        {
            // 2. Execute the action with the policy
            HttpResponseMessage response = await retryPolicy.ExecuteAsync(() => 
            {
                Console.WriteLine("Making API call...");
                // This is the operation we want to protect.
                // We're calling a fake URL to guarantee it fails for the demo.
                return client.GetAsync("https://this-url-will-fail.com/api/data"); 
            });

            if (response.IsSuccessStatusCode)
            {
                Console.WriteLine("Success! API call was successful.");
            }
            else
            {
                Console.WriteLine($"Failed after retries. Final status code: {response.StatusCode}");
            }
        }
        catch (HttpRequestException ex)
        {
            // This will be caught only if all retries fail with this exception
            Console.WriteLine($"Request ultimately failed after all retries. Error: {ex.Message}");
        }
    }
}