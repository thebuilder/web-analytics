using System.Reflection;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Services;

namespace TheBuilder.WebAnalytics.Services;

/// <summary>
///     Members Umbraco 18 moved to a base interface. The .NET 10 build is compiled against Umbraco 17 and
///     runs on 18 too, where calling them directly throws a <see cref="MissingMethodException" />, so they
///     are looked up on whichever interface has them.
/// </summary>
internal static class MovedMembers
{
    private static readonly Func<IPublishedContent, int> Id =
        Find<IPublishedContent>(type => type.GetProperty("Id")?.GetMethod, "Id")
            .CreateDelegate<Func<IPublishedContent, int>>();

    private static readonly Func<IPublishedContent, IReadOnlyDictionary<string, PublishedCultureInfo>> Cultures =
        Find<IPublishedContent>(type => type.GetProperty("Cultures")?.GetMethod, "Cultures")
            .CreateDelegate<Func<IPublishedContent, IReadOnlyDictionary<string, PublishedCultureInfo>>>();

    private static readonly Func<IContentService, Guid, IContent?> GetById =
        Find<IContentService>(type => type.GetMethod("GetById", [typeof(Guid)]), "GetById")
            .CreateDelegate<Func<IContentService, Guid, IContent?>>();

    public static int GetId(this IPublishedContent content) => Id(content);

    public static IReadOnlyDictionary<string, PublishedCultureInfo> GetCultures(this IPublishedContent content) => Cultures(content);

    public static IContent? GetByKey(this IContentService contentService, Guid key) => GetById(contentService, key);

    private static MethodInfo Find<TOwner>(Func<Type, MethodInfo?> find, string name) =>
        typeof(TOwner).GetInterfaces().Prepend(typeof(TOwner)).Select(find).FirstOrDefault(method => method is not null)
            ?? throw new MissingMethodException(typeof(TOwner).FullName, name);
}
