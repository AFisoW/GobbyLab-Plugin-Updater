using System;
using System.IO;
using System.Net;
using System.Net.Cache;
using System.Runtime.Serialization;
using System.Text.RegularExpressions;

namespace BH;

internal static class GitHub
{
	public static Release Get(Component c)
    {
        // GitHub raw Contents response for this component, never the shared repo's latest release.
        Manifest m=null;
        if(c.UsesManifest)
        {
            using var json=Read(c.Api+"/contents/"+c.ManifestPath+"?ref=main",true);
            m=Manifest.Parse(c,json);
        }
        using var release=Read(c.Api+"/releases/"+(m==null?"latest":"tags/"+m.tag),false);
        return Release.Parse(release,c,m);
    }

    internal static MemoryStream Read(string url,bool raw)
    {
        Log.Write("GET "+url);
        using var response=Open(url,false,raw);
        using var stream=response.GetResponseStream();
        using var data=new MemoryStream();
        Download.Copy(stream,data,2097152L,null);
        return new MemoryStream(data.ToArray(),false);
    }

    public static HttpWebResponse Open(string url, bool asset, bool raw=false)
	{
		Uri uri = new Uri(url);
		for (int i = 0; i < 5; i++)
		{
			Stop.Require(uri.Scheme == "https" && uri.IsDefaultPort && uri.UserInfo == "" && ((!asset) ? (uri.Host == "api.github.com") : (uri.Host == "github.com" || uri.Host == "release-assets.githubusercontent.com" || uri.Host == "objects.githubusercontent.com")), "Unexpected GitHub redirect. Download blocked.");
			HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create(uri);
			httpWebRequest.Method = "GET";
			httpWebRequest.UserAgent = "GobbyLab-Plugin-Updater/" + Changelog.AppVersion;
			httpWebRequest.Timeout = 20000;
			httpWebRequest.ReadWriteTimeout = 20000;
			httpWebRequest.AllowAutoRedirect = false;
			httpWebRequest.CachePolicy = new RequestCachePolicy(RequestCacheLevel.NoCacheNoStore);
			if (!asset)
			{
				httpWebRequest.Accept = raw ? "application/vnd.github.raw+json" : "application/vnd.github+json";
			}
			HttpWebResponse httpWebResponse;
			try
			{
				httpWebResponse = (HttpWebResponse)httpWebRequest.GetResponse();
			}
			catch (WebException ex) when (ex.Response is HttpWebResponse)
			{
				using HttpWebResponse httpWebResponse2 = (HttpWebResponse)ex.Response;
				int statusCode = (int)httpWebResponse2.StatusCode;
				if (raw && statusCode==404) throw new MissingManifest();
                throw new Stop("GitHub returned HTTP " + statusCode + ((statusCode == 403 || statusCode == 429) ? ". Access denied or rate limit reached. Try later." : ". Check the release and try again."));
			}
			if (httpWebResponse.StatusCode == HttpStatusCode.OK)
			{
				return httpWebResponse;
			}
			using (httpWebResponse)
			{
				int statusCode2 = (int)httpWebResponse.StatusCode;
				Stop.Require(asset && (statusCode2 == 301 || statusCode2 == 302 || statusCode2 == 303 || statusCode2 == 307 || statusCode2 == 308) && !string.IsNullOrEmpty(httpWebResponse.Headers["Location"]), "Unexpected HTTP response " + statusCode2 + ".");
				uri = new Uri(uri, httpWebResponse.Headers["Location"]);
			}
		}
		throw new Stop("Too many download redirects.");
	}
}
