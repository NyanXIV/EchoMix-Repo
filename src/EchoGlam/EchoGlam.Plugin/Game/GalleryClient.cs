using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using EchoGlam.Shared;
using Newtonsoft.Json;

namespace EchoGlam.Game;

public static class GalleryClient
{
	private static readonly HttpClient Http = new HttpClient
	{
		Timeout = TimeSpan.FromSeconds(30L)
	};

	private const string OwnerHeader = "X-EchoGlam-Owner";

	private static string BaseUrl => RelayEndpoints.BaseUrl;

	public static Task<GlamourPage> BrowseAsync(GalleryQuery query, string ownerKey, CancellationToken cancel)
	{
		StringBuilder url = new StringBuilder(BaseUrl + "/glamours?sort=" + Uri.EscapeDataString(query.Sort));
		StringBuilder stringBuilder = url;
		StringBuilder stringBuilder2 = stringBuilder;
		StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(6, 1, stringBuilder);
		handler.AppendLiteral("&page=");
		handler.AppendFormatted(Math.Max(0, query.Page));
		stringBuilder2.Append(ref handler);
		if (!string.IsNullOrWhiteSpace(query.Text))
		{
			stringBuilder = url;
			StringBuilder stringBuilder3 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(3, 1, stringBuilder);
			handler.AppendLiteral("&q=");
			handler.AppendFormatted(Uri.EscapeDataString(query.Text));
			stringBuilder3.Append(ref handler);
		}
		uint? jobId = query.JobId;
		if (jobId.HasValue)
		{
			uint job = jobId.GetValueOrDefault();
			if (job != 0)
			{
				stringBuilder = url;
				StringBuilder stringBuilder4 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(5, 1, stringBuilder);
				handler.AppendLiteral("&job=");
				handler.AppendFormatted(job);
				stringBuilder4.Append(ref handler);
			}
		}
		byte? race = query.Race;
		if (race.HasValue)
		{
			byte race2 = race.GetValueOrDefault();
			if (race2 > 0)
			{
				stringBuilder = url;
				StringBuilder stringBuilder5 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(6, 1, stringBuilder);
				handler.AppendLiteral("&race=");
				handler.AppendFormatted(race2);
				stringBuilder5.Append(ref handler);
			}
		}
		race = query.Sex;
		if (race.HasValue)
		{
			byte sex = race.GetValueOrDefault();
			stringBuilder = url;
			StringBuilder stringBuilder6 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(5, 1, stringBuilder);
			handler.AppendLiteral("&sex=");
			handler.AppendFormatted(sex);
			stringBuilder6.Append(ref handler);
		}
		if (!string.IsNullOrWhiteSpace(query.Tag))
		{
			stringBuilder = url;
			StringBuilder stringBuilder7 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(5, 1, stringBuilder);
			handler.AppendLiteral("&tag=");
			handler.AppendFormatted(Uri.EscapeDataString(query.Tag));
			stringBuilder7.Append(ref handler);
		}
		jobId = query.ItemId;
		if (jobId.HasValue)
		{
			uint item = jobId.GetValueOrDefault();
			if (item != 0)
			{
				stringBuilder = url;
				StringBuilder stringBuilder8 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(6, 1, stringBuilder);
				handler.AppendLiteral("&item=");
				handler.AppendFormatted(item);
				stringBuilder8.Append(ref handler);
			}
		}
		if (!string.IsNullOrWhiteSpace(query.AuthorId))
		{
			stringBuilder = url;
			StringBuilder stringBuilder9 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(8, 1, stringBuilder);
			handler.AppendLiteral("&author=");
			handler.AppendFormatted(Uri.EscapeDataString(query.AuthorId));
			stringBuilder9.Append(ref handler);
		}
		return RequireAsync<GlamourPage>(HttpMethod.Get, url.ToString(), ownerKey, null, cancel);
	}

	public static Task<GlamourPage> FavouritesAsync(string ownerKey, CancellationToken cancel)
	{
		return RequireAsync<GlamourPage>(HttpMethod.Get, BaseUrl + "/favourites", ownerKey, null, cancel);
	}

	public static Task<GlamourDetail?> DetailAsync(string id, string ownerKey, CancellationToken cancel)
	{
		return OptionalAsync<GlamourDetail>(HttpMethod.Get, BaseUrl + "/glamours/" + Uri.EscapeDataString(id), ownerKey, null, cancel);
	}

	public static Task<ProfileDetail?> ProfileAsync(string id, string ownerKey, CancellationToken cancel)
	{
		return OptionalAsync<ProfileDetail>(HttpMethod.Get, BaseUrl + "/profiles/" + Uri.EscapeDataString(id), ownerKey, null, cancel);
	}

	public static Task<ProfileDetail> MyProfileAsync(string ownerKey, CancellationToken cancel)
	{
		return RequireAsync<ProfileDetail>(HttpMethod.Get, BaseUrl + "/profiles/me", ownerKey, null, cancel);
	}

	public static async Task<GallerySettings> SettingsAsync(CancellationToken cancel)
	{
		try
		{
			return await RequireAsync<GallerySettings>(HttpMethod.Get, BaseUrl + "/tags", string.Empty, null, cancel).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception)
		{
			return new GallerySettings();
		}
	}

	public static string ImageUrl(GlamourSummary entry, int index, bool card)
	{
		return $"{BaseUrl}/glamours/{Uri.EscapeDataString(entry.Id)}/image/{index}?card={(card ? 1 : 0)}&v={Uri.EscapeDataString(entry.ImageStamp)}";
	}

	public static string AvatarUrl(ProfileSummary profile)
	{
		return $"{BaseUrl}/profiles/{Uri.EscapeDataString(profile.Id)}/avatar?v={Uri.EscapeDataString(profile.ImageStamp)}";
	}

	public static string BannerUrl(ProfileSummary profile)
	{
		return $"{BaseUrl}/profiles/{Uri.EscapeDataString(profile.Id)}/banner?v={Uri.EscapeDataString(profile.ImageStamp)}";
	}

	public static async Task<byte[]> ImageBytesAsync(string url, CancellationToken cancel)
	{
		using HttpResponseMessage response = await Http.GetAsync(url, cancel).ConfigureAwait(continueOnCapturedContext: false);
		response.EnsureSuccessStatusCode();
		return await response.Content.ReadAsByteArrayAsync(cancel).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static Task<ToggleResult> VoteAsync(string id, string ownerKey, CancellationToken cancel)
	{
		return RequireAsync<ToggleResult>(HttpMethod.Post, BaseUrl + "/glamours/" + Uri.EscapeDataString(id) + "/vote", ownerKey, Empty(), cancel);
	}

	public static Task<ToggleResult> FavouriteAsync(string id, string ownerKey, CancellationToken cancel)
	{
		return RequireAsync<ToggleResult>(HttpMethod.Post, BaseUrl + "/glamours/" + Uri.EscapeDataString(id) + "/favourite", ownerKey, Empty(), cancel);
	}

	public static Task<ToggleResult> FollowAsync(string profileId, string ownerKey, CancellationToken cancel)
	{
		return RequireAsync<ToggleResult>(HttpMethod.Post, BaseUrl + "/profiles/" + Uri.EscapeDataString(profileId) + "/follow", ownerKey, Empty(), cancel);
	}

	public static Task ReportGlamourAsync(ReportSubmission report, CancellationToken cancel)
	{
		return RequireAsync<object>(HttpMethod.Post, BaseUrl + "/glamours/" + Uri.EscapeDataString(report.TargetId) + "/report", report.OwnerKey, Json(report), cancel);
	}

	public static Task ReportProfileAsync(ReportSubmission report, CancellationToken cancel)
	{
		return RequireAsync<object>(HttpMethod.Post, BaseUrl + "/profiles/" + Uri.EscapeDataString(report.TargetId) + "/report", report.OwnerKey, Json(report), cancel);
	}

	public static Task<ProfileDetail> UpdateProfileAsync(ProfileSubmission profile, CancellationToken cancel)
	{
		return RequireAsync<ProfileDetail>(HttpMethod.Post, BaseUrl + "/profiles", profile.OwnerKey, Json(profile), cancel);
	}

	public static Task<ProfileDetail> SetPictureAsync(bool avatar, byte[]? jpeg, string ownerKey, CancellationToken cancel)
	{
		string url = BaseUrl + "/profiles/" + (avatar ? "avatar" : "banner");
		if (jpeg == null)
		{
			return RequireAsync<ProfileDetail>(HttpMethod.Post, url, ownerKey, Empty(), cancel);
		}
		MultipartFormDataContent form = new MultipartFormDataContent();
		ByteArrayContent picture = new ByteArrayContent(jpeg);
		picture.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
		form.Add(picture, "image", "picture.jpg");
		return RequireAsync<ProfileDetail>(HttpMethod.Post, url, ownerKey, form, cancel);
	}

	public static async Task<GlamourSubmitResult> SubmitAsync(GlamourSubmission submission, IReadOnlyList<byte[]> images, CancellationToken cancel)
	{
		using MultipartFormDataContent form = new MultipartFormDataContent();
		StringContent document = new StringContent(JsonConvert.SerializeObject((object)submission));
		document.Headers.ContentType = new MediaTypeHeaderValue("application/json");
		form.Add(document, "submission");
		for (int i = 0; i < images.Count; i++)
		{
			ByteArrayContent picture = new ByteArrayContent(images[i]);
			picture.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
			form.Add(picture, $"image{i}", $"shot{i}.jpg");
		}
		using HttpRequestMessage request = Build(HttpMethod.Post, BaseUrl + "/glamours", submission.OwnerKey, form);
		using HttpResponseMessage response = await Http.SendAsync(request, cancel).ConfigureAwait(continueOnCapturedContext: false);
		string body = await response.Content.ReadAsStringAsync(cancel).ConfigureAwait(continueOnCapturedContext: false);
		if (!response.IsSuccessStatusCode)
		{
			return new GlamourSubmitResult
			{
				Accepted = false,
				Reason = Explain(body, response.StatusCode.ToString())
			};
		}
		return JsonConvert.DeserializeObject<GlamourSubmitResult>(body) ?? new GlamourSubmitResult
		{
			Accepted = false,
			Reason = "The gallery sent back nothing readable."
		};
	}

	public static async Task<bool> DeleteAsync(string id, string ownerKey, CancellationToken cancel)
	{
		using HttpRequestMessage request = Build(HttpMethod.Delete, BaseUrl + "/glamours/" + Uri.EscapeDataString(id), ownerKey, null);
		using HttpResponseMessage response = await Http.SendAsync(request, cancel).ConfigureAwait(continueOnCapturedContext: false);
		return response.IsSuccessStatusCode;
	}

	private static HttpContent Empty()
	{
		return new ByteArrayContent(Array.Empty<byte>());
	}

	private static HttpContent Json(object payload)
	{
		return new StringContent(JsonConvert.SerializeObject(payload), Encoding.UTF8, "application/json");
	}

	private static HttpRequestMessage Build(HttpMethod method, string url, string ownerKey, HttpContent? content)
	{
		HttpRequestMessage request = new HttpRequestMessage(method, url)
		{
			Content = content
		};
		if (!string.IsNullOrEmpty(ownerKey))
		{
			request.Headers.Add("X-EchoGlam-Owner", ownerKey);
		}
		return request;
	}

	private static async Task<T> RequireAsync<T>(HttpMethod method, string url, string ownerKey, HttpContent? content, CancellationToken cancel)
	{
		using HttpRequestMessage request = Build(method, url, ownerKey, content);
		using HttpResponseMessage response = await Http.SendAsync(request, cancel).ConfigureAwait(continueOnCapturedContext: false);
		string body = await response.Content.ReadAsStringAsync(cancel).ConfigureAwait(continueOnCapturedContext: false);
		if (!response.IsSuccessStatusCode)
		{
			throw new InvalidOperationException(Explain(body, response.StatusCode.ToString()));
		}
		if (typeof(T) == typeof(object))
		{
			return default(T);
		}
		T val = JsonConvert.DeserializeObject<T>(body);
		if (val == null)
		{
			throw new InvalidOperationException("The gallery sent back nothing readable.");
		}
		return val;
	}

	private static async Task<T?> OptionalAsync<T>(HttpMethod method, string url, string ownerKey, HttpContent? content, CancellationToken cancel) where T : class
	{
		using HttpRequestMessage request = Build(method, url, ownerKey, content);
		using HttpResponseMessage response = await Http.SendAsync(request, cancel).ConfigureAwait(continueOnCapturedContext: false);
		string body = await response.Content.ReadAsStringAsync(cancel).ConfigureAwait(continueOnCapturedContext: false);
		if (response.StatusCode == HttpStatusCode.NotFound)
		{
			return null;
		}
		if (!response.IsSuccessStatusCode)
		{
			throw new InvalidOperationException(Explain(body, response.StatusCode.ToString()));
		}
		return JsonConvert.DeserializeObject<T>(body) ?? throw new InvalidOperationException("The gallery sent back nothing readable.");
	}

	private static string Explain(string body, string fallback)
	{
		try
		{
			GalleryError error = JsonConvert.DeserializeObject<GalleryError>(body);
			if (!string.IsNullOrWhiteSpace(error?.Message))
			{
				return error.Message;
			}
		}
		catch
		{
		}
		return fallback;
	}
}
