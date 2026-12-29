using Application.Areas.Suggestions.Commands;
using Application.Areas.Suggestions.Queries;
using Application.Areas.Suggestions.ViewModels;
using Global.Abstractions.Areas.Suggestions;
using Microsoft.AspNetCore.Authorization;
using Web.Areas.GiftingGroup.Controllers;
using static Global.Settings.GlobalSettings;

namespace Web.Areas.Suggestions.Controllers;

[Area(AreaNames.Suggestions)]
[Authorize]
public sealed class HomeController : BaseController
{
    public HomeController(IServiceProvider services, SignInManager<IdentityUser> signInManager) : base(services, signInManager)
    {
    }

    public async Task<IActionResult> Index()
    {
        MySuggestionsVm model = await GetMySuggestionsVm();
        return View(model);
    }

    private async Task<MySuggestionsVm> GetMySuggestionsVm()
    {
        IQueryable<ISuggestion> suggestions = await Send(new GetCurrentUserSuggestionsQuery());
        var model = new MySuggestionsVm(suggestions, HomeModel.GiftingGroups);
        return model;
    }

    [HttpGet]
    public async Task<IActionResult> MySuggestionsGrid()
    {
        MySuggestionsVm model = await GetMySuggestionsVm();
        return PartialView("_MySuggestionsGrid", model);
    }

    [HttpGet]
    public async Task<IActionResult> AddSuggestion(int? giftingGroupKey = null)
    {
        var suggestion = await Send(new ManageSuggestionQuery(null, giftingGroupKey));

        var model = new ManageSuggestionVm { Action = nameof(AddSuggestion) }; 
        Mapper.Map(suggestion, model);
        model.Priority = 3;
        model.ReturnUrl = Url.Action(nameof(Index));

        if (model.YearGroupUserLinks.Count == 1)
            model.YearGroupUserLinks[0].ApplyToGroup = true;

        return View("ManageSuggestion", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddSuggestion(ManageSuggestionVm model)
    {
        return await SaveSuggestion(model);
    }

    [HttpGet]
    public async Task<IActionResult> EditSuggestion(int suggestionKey)
    {
        var suggestion = await Send(new ManageSuggestionQuery(suggestionKey, null));
        var model = new ManageSuggestionVm { Action = nameof(EditSuggestion) };
        Mapper.Map(suggestion, model);
        model.IsModal = true;
        return PartialView("_ManageSuggestionModal", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditSuggestion(ManageSuggestionVm model)
    {
        return await SaveSuggestion(model);
    }

    private async Task<IActionResult> SaveSuggestion(ManageSuggestionVm model)
    {
        ModelState.Clear();
        bool update = model.SuggestionKey > 0;

        string yearGroupUrl = GetYearGroupUrl();
        var commandResult = await Send(new SaveSuggestionCommand<ManageSuggestionVm>(model, yearGroupUrl), new ManageSuggestionVmValidator());

        if (commandResult.Success)
        {
            string changed = update ? "updated" : "added";
            string message = $"Suggestion {changed} successfully.";

            if (string.IsNullOrEmpty(model.ReturnUrl))
            {
                if (model.IsModal)
                {
                    return Ok(message);
                }

                model.ReturnUrl = Url.Action(nameof(Index));
            }

            return RedirectWithMessage(model.ReturnUrl, message);
        }
        else if (model.IsModal)
        {
            return PartialView("_ManageSuggestionModal", model);
        }
        else
        {
            return View("ManageSuggestion", model);
        }
    }

    [HttpPost]
    public async Task<IActionResult> DeleteSuggestion(int suggestionKey)
    {
        string yearGroupUrl = GetYearGroupUrl();
        var commandResult = await Send(new DeleteSuggestionCommand(suggestionKey, yearGroupUrl), null);
        return SuccessOrFailureMessage(commandResult, "Suggestion deleted succesfully.");
    }

    private string GetYearGroupUrl()
    {
        return GetFullUrl<ParticipateController>(nameof(ParticipateController.Year), AreaNames.GiftingGroup, new { giftingGroupKey = 0 });
    }
}
