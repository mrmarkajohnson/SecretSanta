using Application.Areas.Messages.BaseModels;
using Global.Extensions.Exceptions;
using static Global.Settings.MessageSettings;

namespace Application.Areas.Suggestions.Commands;

public sealed class DeleteSuggestionCommand : BaseCommand<int>
{
    private string _yearGroupUrl;

    public DeleteSuggestionCommand(int suggestionKey, string yearGroupUrl) : base(suggestionKey)
    {
        _yearGroupUrl = yearGroupUrl;
    }

    protected override Task<ICommandResult<int>> HandlePostValidation()
    {
        Santa_User dbCurrentSantaUser = GetCurrentSantaUser(s => s.Suggestions);

        if (Item > 0)
        {
            Santa_Suggestion? dbSuggestion = dbCurrentSantaUser.Suggestions.FirstOrDefault(x => x.SuggestionKey == Item);
            
            if (dbSuggestion != null)
            {
                HandleGroupLinks(dbCurrentSantaUser, dbSuggestion); // do this first, so the 'IsActive' extension still returns true

                if (dbSuggestion.DateCreated.Year < GlobalSettings.CurrentYear && dbSuggestion.YearGroupUserLinks.Any())
                {
                    dbSuggestion.DateArchived ??= DateTime.Now;
                }
                else
                {
                    dbSuggestion.DateDeleted ??= DateTime.Now;
                }
            }
            else
            {
                throw new NotFoundException("Suggestion");
            }
        }
        else
        {
            throw new NotFoundException("Suggestion");
        }

        return SaveAndReturnSuccess();
    }

    private void HandleGroupLinks(Santa_User dbSantaUser, Santa_Suggestion dbSuggestion)
    {
        var dbLinks = dbSuggestion.YearGroupUserLinks
            .AsNoTracking()
            .Where(SuggestionLinkExpressions.IsActive(false))
            .ToList();

        foreach (var dbLink in dbLinks)
        {
            MessageGifter(dbSantaUser, dbLink.YearGroupUser);
        }
    }

    private void MessageGifter(Santa_User dbSantaUser, Santa_YearGroupUser dbYearGroupUser)
    {
        var dbYear = dbYearGroupUser.GiftingGroupYear;
        var dbGifter = dbYear.Users.FirstOrDefault(x => x.RecipientSantaUserKey == dbSantaUser.SantaUserKey);
        string yearGroupUrl = _yearGroupUrl.Replace("giftingGroupKey=0", $"giftingGroupKey={dbYear.GiftingGroupKey}");

        if (dbGifter != null)
        {
            string text = $"A suggestion has been removed from the '{dbYear.GiftingGroup.Name}' group. Please review " +
                $"your recipient's other suggestions at the {MessageLink(yearGroupUrl, "Gifting Group Year", false)} page.";

            var message = new SendSantaMessage
            {
                RecipientType = MessageRecipientType.Gifter,
                HeaderText = "Your gift recipient has removed a suggestion",
                MessageText = text,
                Important = true,
                CanReply = false,
                ShowAsFromSanta = true
            };

            SendMessage(message, dbSantaUser, dbGifter.SantaUser, dbYearGroupUser.GiftingGroupYear);
        }
    }
}
