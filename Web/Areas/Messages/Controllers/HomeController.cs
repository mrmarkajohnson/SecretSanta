using Application.Areas.GiftingGroup.Queries;
using Application.Areas.Messages.Commands;
using Application.Areas.Messages.Queries;
using Application.Areas.Messages.ViewModels;
using Global.Abstractions.Areas.GiftingGroup;
using Global.Abstractions.Areas.Messages;
using Global.Extensions.Exceptions;
using Global.Helpers;
using Microsoft.AspNetCore.Authorization;
using static Global.Settings.GiftingGroupSettings;
using static Global.Settings.GlobalSettings;
using static Global.Settings.MessageSettings;

namespace Web.Areas.Messages.Controllers;

[Area(AreaNames.Messages)]
[Authorize]
public sealed class HomeController : BaseController
{
    public HomeController(IServiceProvider services, SignInManager<IdentityUser> signInManager) : base(services, signInManager)
    {
    }

    public async Task<IActionResult> Index()
    {
        return await ViewMessages(null);
    }

    [HttpGet]
    public async Task<IActionResult> ViewMessages(int? messageKey, int? messageRecipientKey = null)
    {
        if (AjaxRequest())
            return await MessagesGrid();

        var model = new ViewMessagesVm(messageKey, messageRecipientKey);
        model.Messages = await GetMessages();

        return View("Index", model);
    }

    [HttpGet]
    public async Task<IActionResult> MessagesGrid()
    {
        IQueryable<ISantaMessage> messages = await GetMessages();
        return PartialView("_MessagesGrid", messages);
    }

    private async Task<IQueryable<ISantaMessage>> GetMessages()
    {
        return await Send(new GetMessagesQuery());
    }

    public async Task<IActionResult> SentMessages()
    {
        if (AjaxRequest())
            return await SentMessagesGrid();

        IQueryable<ISentMessage> messages = await GetSentMessages();
        return View(messages);
    }

    [HttpGet]
    public async Task<IActionResult> SentMessagesGrid()
    {
        IQueryable<ISentMessage> messages = await GetSentMessages();
        return PartialView("_SentMessagesGrid", messages);
    }

    private async Task<IQueryable<ISentMessage>> GetSentMessages()
    {
        return await Send(new SentMessagesQuery());
    }

    [HttpGet]
    public async Task<IActionResult> ViewMessage(int messageKey, int? messageRecipientKey)
    {
        try
        {
            IReadMessage message = await Send(new ViewMessageQuery(messageKey, messageRecipientKey));
            var model = Mapper.Map<ReadMessageVm>(message);
            return PartialView("_ViewMessageModal", model);
        }
        catch (NotFoundException ex)
        {
            return StatusCode(StatusCodes.Status422UnprocessableEntity, ex.Message);
        }
    }

    [HttpGet]
    public async Task<IActionResult> ViewSentMessage(int messageKey)
    {
        try
        {
            IReadSentMessage message = await Send(new ViewSentMessageQuery(messageKey));
            var model = Mapper.Map<ReadSentMessageVm>(message);
            return PartialView("_ViewMessageModal", model);
        }
        catch (NotFoundException ex)
        {
            return StatusCode(StatusCodes.Status422UnprocessableEntity, ex.Message);
        }
    }

    [HttpGet]
    public async Task<IActionResult> WriteMessage(int? giftingGroupKey)
    {
        WriteMessageVm model = await GetSendMessageModel(giftingGroupKey);
        model.ReturnUrl = Url.Action(nameof(SentMessages));
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> MessageGiftRecipient(int giftingGroupKey, int? calendarYear)
    {
        WriteMessageVm model = await GetSendMessageModel(giftingGroupKey);
        model.CalendarYear = calendarYear ?? CurrentYear;
        model.RecipientType = MessageRecipientType.GiftRecipient;

        model.ReturnUrl = Url.Action(nameof(SentMessages));
        return View(nameof(WriteMessage), model);
    }

    private async Task<WriteMessageVm> GetSendMessageModel(int? giftingGroupKey)
    {
        var model = new WriteMessageVm
        {
            GiftingGroupKey = giftingGroupKey,
            AddSuggestionUrl = GetFullUrl<Suggestions.Controllers.HomeController>(nameof(Suggestions.Controllers.HomeController.AddSuggestion), AreaNames.Suggestions),
            GiftingGroups = HomeModel.GiftingGroups
        };

        if (model.GiftingGroupKey > 0)
        {
            if (!model.GiftingGroups.Any(x => x.GiftingGroupKey == model.GiftingGroupKey.Value))
            {
                model.GiftingGroupKey = null;
            }
            else
            {
                model.CalendarYear = model.GiftingGroups.First(x => x.GiftingGroupKey == model.GiftingGroupKey).CurrentYear;
            }
        }
        else if (model.GiftingGroups.Count == 1)
        {
            model.GiftingGroupKey = model.GiftingGroups.First().GiftingGroupKey;
            model.CalendarYear = model.GiftingGroups.First().CurrentYear;
        }

        model.GroupKeyPreset = model.GiftingGroupKey > 0;

        await AddGroupMembers(model);
        return model;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChooseMessageRecipient(ChooseMessageRecipientVm model)
    {
        await AddGroupMembers(model);
        return PartialView("_ChooseMessageRecipient", model);
    }

    private async Task AddGroupMembers(ChooseMessageRecipientVm model)
    {
        if (model.GiftingGroupKey > 0)
        {
            var groupMembers = (await Send(new GetGiftingGroupMembersQuery(model.GiftingGroupKey.Value, OtherGroupMembersType.MessageRecipients))).ToList();
            model.OtherGroupMembers = groupMembers.Where(x => x.SantaUserKey != HomeModel.CurrentUser?.SantaUserKey).ToList();

            model.GroupAdmin = groupMembers.FirstOrDefault(x => x.SantaUserKey == HomeModel.CurrentUser?.SantaUserKey)?.MemberStatus == GroupMemberStatus.Admin;
            // TODO: Process group admins label if the current user is an admin, but there are also other admins
        }
        else
        {
            model.OtherGroupMembers = new List<IGroupMember>();
        }
    }

    [HttpGet]
    public async Task<IActionResult> Reply(int messageKey, int? messageRecipientKey)
    {
        try
        {
            var model = new WriteReplyVm();
            await SetUpReply(model, messageKey, messageRecipientKey);
            return PartialView("_WriteMessageModal", model);
        }
        catch (NotFoundException ex)
        {
            return StatusCode(StatusCodes.Status422UnprocessableEntity, ex.Message);
        }
    }

    [HttpGet]
    public async Task<IActionResult> ReplyToSent(int messageKey)
    {
        try
        {
            var model = new WriteReplyVm();
            await SetUpReply(model, messageKey, true);
            return PartialView("_WriteMessageModal", model);
        }
        catch (NotFoundException ex)
        {
            return StatusCode(StatusCodes.Status422UnprocessableEntity, ex.Message);
        }
    }

    private async Task SetUpReply(WriteMessageVm model, int replyToMessageKey, int? messageRecipientKey)
    {
        IReadMessage originalMessage = await Send(new ViewMessageQuery(replyToMessageKey, messageRecipientKey));
        SetUpReply(model, originalMessage, originalMessage.IsSentMessage);
    }

    private async Task SetUpReply(WriteMessageVm model, int replyToMessageKey, bool replyToSentMessage)
    {
        IReadMessage originalMessage = replyToSentMessage
            ? await Send(new ViewSentMessageQuery(replyToMessageKey))
            : await Send(new ViewMessageQuery(replyToMessageKey));

        SetUpReply(model, originalMessage, replyToSentMessage || originalMessage.IsSentMessage);
    }

    private void SetUpReply(WriteMessageVm model, IReadMessage originalMessage, bool replyToSentMessage)
    {
        if (originalMessage != null)
        {
            model.ReplyToMessageKey = originalMessage.MessageKey;
            model.GiftingGroupKey = originalMessage.GiftingGroupKey;
            model.GroupName = originalMessage.GroupName;
            model.IsModal = true;
            model.ReturnUrl = Url.Action(nameof(SentMessages));
            model.OriginalRecipientType = originalMessage.RecipientType;
            model.ReplyToName = originalMessage.SenderName;

            if (string.IsNullOrWhiteSpace(model.HeaderText))
                model.HeaderText = "RE: " + originalMessage.HeaderText.TrimStart("RE: ");

            model.PreviousMessages = (new List<ISantaMessage> { originalMessage })
                .Union(originalMessage.PreviousMessages)
                .ToList();

            model.LaterMessages = originalMessage.LaterMessages;

            if (replyToSentMessage || originalMessage.IsSentMessage)
            {
                model.ReplyToName = originalMessage.SenderToDescription();
            }
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> WriteMessage(WriteMessageVm model)
    {
        return await SendMessage(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reply(WriteReplyVm model)
    {
        return await SendMessage(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SendMessage(WriteMessageVm model)
    {
        ModelState.Clear();

        model.GiftingGroups = HomeModel.GiftingGroups;
        await AddGroupMembers(model);

        var commandResult = await Send(new WriteMessageCommand<WriteMessageVm>(model), new WriteMessageVmValidator());

        if (commandResult.Success)
        {
            string message = "Message sent successfully.";

            if (string.IsNullOrEmpty(model.ReturnUrl))
            {
                if (model.IsModal)
                {
                    return Ok(message);
                }

                model.ReturnUrl = Url.Action(nameof(SentMessages));
            }

            return RedirectWithMessage(model.ReturnUrl, message);
        }
        else
        {
            return await SendMessageFailed(model);
        }
    }

    private async Task<IActionResult> SendMessageFailed(WriteMessageVm model)
    {
        if (model.ReplyToMessageKey > 0)
        {
            await SetUpReply(model, model.ReplyToMessageKey.Value, false);
        }
        
        if (model.RecipientType != MessageRecipientType.SystemAdmins)
        {
            model.SetDisplayRecipientType();
            model.AddSuggestionUrl = GetFullUrl<Suggestions.Controllers.HomeController>(nameof(Suggestions.Controllers.HomeController.AddSuggestion), AreaNames.Suggestions);
        }

        if (model.IsModal)
        {
            return PartialView("_WriteMessageModal", model);
        }
        else
        {
            return View("WriteMessage", model);
        }
    }

    [HttpGet]
    public IActionResult ReportIssue(string path)
    {
        path = path.Trim('/').Trim();
        
        var model = new ReportIssueVm 
        { 
            IsModal = true,
            HeaderText = path.IsNotEmpty() ? $"Issue at {path}" : "Issue on homepage",
            ReturnUrl = path
        };

        return PartialView("_WriteMessageModal", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReportIssue(ReportIssueVm model)
    {
        model.IsModal = true; // just in case
        return await SendMessage(model);
    }
}
