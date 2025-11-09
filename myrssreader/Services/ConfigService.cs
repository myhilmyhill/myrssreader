using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace myrssreader.Services;

public class ConfigService
{
    public List<string> GetFeedUrls()
    {
        var urls = new List<string>();
        var envVars = Environment.GetEnvironmentVariables();
        foreach (DictionaryEntry entry in envVars)
        {
            var key = entry.Key.ToString();
            if (key.StartsWith("FEED_URLS", StringComparison.OrdinalIgnoreCase))
            {
                var value = entry.Value?.ToString();
                if (!string.IsNullOrWhiteSpace(value))
                {
                    urls.AddRange(value.Split(',', StringSplitOptions.RemoveEmptyEntries));
                }
            }
        }
        return urls.Distinct().ToList();
    }
}
