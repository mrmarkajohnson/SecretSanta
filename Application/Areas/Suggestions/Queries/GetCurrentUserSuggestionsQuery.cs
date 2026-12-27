using AutoMapper.QueryableExtensions;
using Global.Abstractions.Areas.Suggestions;
using Microsoft.EntityFrameworkCore;

namespace Application.Areas.Suggestions.Queries;

public sealed class GetCurrentUserSuggestionsQuery : BaseQuery<IQueryable<ISuggestion>>
{
    protected override Task<IQueryable<ISuggestion>> Handle()
    {
        Santa_User dbCurrentSantaUser = GetCurrentSantaUser(s => s.Suggestions);

        var dbSuggestions = dbCurrentSantaUser.Suggestions
            .AsNoTracking()
            .Where(SuggestionExpressions.IsActive())
            .AsQueryable()
            .ProjectTo<ISuggestion>(Mapper.ConfigurationProvider);

        return Result(dbSuggestions);
    }
}
