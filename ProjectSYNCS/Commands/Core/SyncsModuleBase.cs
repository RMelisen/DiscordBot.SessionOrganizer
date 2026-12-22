using System.Collections.Concurrent;
using Discord;
using Discord.Interactions;
using Discord.WebSocket;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Commands;

/// <summary>
/// The base of every interaction class, slash commands and button handlers alike: the refusals they
/// share, and how an answer is sent or edited — <c>SendCardAsync</c> and <c>ShowCardAsync</c>
/// for a whole card, <see cref="RewriteAsync"/> for the pieces of a classic message. Discord.Net's own
/// methods are left as they are, except for a command the premium easter egg caught
/// (PremiumPrankService): that interaction's first answer is already spent on the paywall, now edited into
/// « je rigole », so the command's own answers are rerouted — <c>RespondAsync</c> becomes a follow-up,
/// <c>DeferAsync</c> does nothing, and the « original response » it edits, fetches or deletes is that
/// follow-up, never the joke. What can't be rerouted carries <see cref="NoPremiumPrankAttribute"/>.
/// </summary>
public abstract class SyncsModuleBase : InteractionModuleBase<SocketInteractionContext>
{
    // Interactions the prank answered, by id. An entry lives until the interaction's token expires
    // (PremiumPrankService removes it): a command's answers can outlast its handler.
    private static readonly ConcurrentDictionary<ulong, PrankedReply> Pranked = new();

    private sealed class PrankedReply
    {
        // The command deferred privately: an answer built from a later edit stays private.
        public bool DeferredEphemeral;

        // What stands for the command's original response: its first answer, sent as a follow-up.
        public IUserMessage? Original;
    }

    internal static void MarkPranked(ulong interactionId) => Pranked[interactionId] = new PrankedReply();

    internal static void ForgetPranked(ulong interactionId) => Pranked.TryRemove(interactionId, out _);

    private PrankedReply? Prank => Pranked.TryGetValue(Context.Interaction.Id, out var prank) ? prank : null;

    protected override Task DeferAsync(bool ephemeral = false, RequestOptions? options = null)
    {
        if (Prank is not { } prank) return base.DeferAsync(ephemeral, options);
        prank.DeferredEphemeral = ephemeral;
        return Task.CompletedTask;
    }

    protected override async Task RespondAsync(string? text = null, Embed[]? embeds = null, bool isTTS = false,
        bool ephemeral = false, AllowedMentions? allowedMentions = null, RequestOptions? options = null,
        MessageComponent? components = null, Embed? embed = null, PollProperties? poll = null,
        MessageFlags flags = MessageFlags.None)
    {
        if (Prank is not { } prank)
        {
            await base.RespondAsync(text, embeds, isTTS, ephemeral, allowedMentions, options, components, embed, poll, flags);
            return;
        }
        prank.Original = await base.FollowupAsync(text, embeds, isTTS, ephemeral, allowedMentions, options, components, embed, poll, flags);
    }

    // After a defer, the first follow-up is the answer: it becomes the original response.
    protected override async Task<IUserMessage> FollowupAsync(string? text = null, Embed[]? embeds = null,
        bool isTTS = false, bool ephemeral = false, AllowedMentions? allowedMentions = null,
        RequestOptions? options = null, MessageComponent? components = null, Embed? embed = null,
        PollProperties? poll = null, MessageFlags flags = MessageFlags.None)
    {
        var message = await base.FollowupAsync(text, embeds, isTTS, ephemeral, allowedMentions, options, components, embed, poll, flags);
        if (Prank is { Original: null } prank) prank.Original = message;
        return message;
    }

    protected override async Task<IUserMessage> ModifyOriginalResponseAsync(Action<MessageProperties> propBuilder,
        RequestOptions? options = null)
    {
        if (Prank is not { } prank) return await base.ModifyOriginalResponseAsync(propBuilder, options);
        if (prank.Original is { } original)
        {
            await original.ModifyAsync(propBuilder, options);
            return original;
        }

        // Deferred, nothing sent yet: the edit that would have replaced « réfléchit… » is sent instead.
        var props = new MessageProperties();
        propBuilder(props);
        prank.Original = await base.FollowupAsync(
            text: props.Content.GetValueOrDefault() is { Length: > 0 } text ? text : null,
            embeds: props.Embeds.GetValueOrDefault() is { Length: > 0 } embeds ? embeds : null,
            ephemeral: prank.DeferredEphemeral,
            allowedMentions: props.AllowedMentions.GetValueOrDefault(),
            options: options,
            components: props.Components.GetValueOrDefault(),
            embed: props.Embed.GetValueOrDefault(),
            flags: props.Flags.GetValueOrDefault() ?? MessageFlags.None);
        return prank.Original;
    }

    // A modal can only be a first answer. Commands that open one carry [NoPremiumPrank]; one that
    // forgot gets a private apology instead of an exception.
    protected override async Task RespondWithModalAsync(Modal modal, RequestOptions? options = null)
    {
        if (Prank is null)
        {
            await base.RespondWithModalAsync(modal, options);
            return;
        }
        await base.FollowupAsync(ModalLost, ephemeral: true);
    }

    protected override async Task RespondWithModalAsync<TModal>(string customId, RequestOptions? options = null,
        Action<ModalBuilder>? modifyModal = null)
    {
        if (Prank is null)
        {
            await base.RespondWithModalAsync<TModal>(customId, options, modifyModal);
            return;
        }
        await base.FollowupAsync(ModalLost, ephemeral: true);
    }

    /// <summary>
    /// Answers with this Components V2 card and the pictures it shows (<see cref="CardSend"/>): the first
    /// answer, or a follow-up once there is one (a defer counts). Nobody is pinged unless
    /// <paramref name="mentions"/> says who.
    /// </summary>
    protected Task SendCardAsync(MessageComponent card, bool ephemeral = false, AllowedMentions? mentions = null) =>
        CardSend.WithFilesAsync(card, async files =>
        {
            const MessageFlags v2 = MessageFlags.ComponentsV2;
            if (files.Count == 0) await AnswerAsync(null, null, card, ephemeral, mentions, v2);
            else if (Context.Interaction.HasResponded)
                await FollowupWithFilesAsync(files, components: card, ephemeral: ephemeral, allowedMentions: mentions ?? AllowedMentions.None, flags: v2);
            else await RespondWithFilesAsync(files, components: card, ephemeral: ephemeral, allowedMentions: mentions ?? AllowedMentions.None, flags: v2);
        });

    /// <summary>
    /// The same with a classic card, its embed and its buttons drawn together, under <paramref name="text"/>.
    /// </summary>
    protected Task SendCardAsync((Embed Embed, MessageComponent Buttons) card, string? text = null,
        bool ephemeral = false, AllowedMentions? mentions = null) =>
        AnswerAsync(text, card.Embed, card.Buttons, ephemeral, mentions);

    /// <summary>
    /// The same, for a card redrawn later without its buttons being clicked (a game, a draw): gives its message
    /// back, which costs a request when the card is the first answer.
    /// </summary>
    protected async Task<IUserMessage> PostCardAsync((Embed Embed, MessageComponent Buttons) card, string? text = null,
        AllowedMentions? mentions = null) =>
        await AnswerAsync(text, card.Embed, card.Buttons, ephemeral: false, mentions) ?? await GetOriginalResponseAsync();

    // The message when it's a follow-up, null when it's the first answer.
    private async Task<IUserMessage?> AnswerAsync(string? text, Embed? embed, MessageComponent components, bool ephemeral,
        AllowedMentions? mentions, MessageFlags flags = MessageFlags.None)
    {
        mentions ??= AllowedMentions.None;
        if (Context.Interaction.HasResponded)
            return await FollowupAsync(text, embed: embed, components: components, ephemeral: ephemeral, allowedMentions: mentions, flags: flags);
        await RespondAsync(text, embed: embed, components: components, ephemeral: ephemeral, allowedMentions: mentions, flags: flags);
        return null;
    }

    /// <summary>
    /// Rewrites the message this interaction is about (the one the button or the form sits on, or what the
    /// command answered), as the first answer or after a defer. What it keeps: <see cref="MessageEdit.Rewrite"/>.
    /// </summary>
    protected Task RewriteAsync(string? text = null, Embed? embed = null, MessageComponent? buttons = null) =>
        EditAsync(m => m.Rewrite(text, embed, buttons));

    /// <summary>The same message, turned into this Components V2 card with the pictures it shows (<see cref="CardSend"/>).</summary>
    protected Task ShowCardAsync(MessageComponent card) => CardSend.EditAsync(card, EditAsync);

    /// <summary>The same message, with this classic card in place of its own, and <paramref name="text"/> when it changes too.</summary>
    protected Task ShowCardAsync((Embed Embed, MessageComponent Buttons) card, string? text = null) =>
        RewriteAsync(text, card.Embed, card.Buttons);

    private Task EditAsync(Action<MessageProperties> edit) => Context.Interaction switch
    {
        { HasResponded: true } => ModifyOriginalResponseAsync(edit),
        SocketMessageComponent click => click.UpdateAsync(edit),
        SocketModal form => form.UpdateAsync(edit),
        _ => ModifyOriginalResponseAsync(edit),
    };

    /// <summary>The button clicked sits on a private message (a panel, a confirmation), not on a public card.</summary>
    protected bool OnEphemeral =>
        Context.Interaction is SocketMessageComponent click && click.Message.Flags?.HasFlag(MessageFlags.Ephemeral) == true;

    /// <summary>
    /// A refusal, for them alone, whatever was answered so far. After a command's public defer a follow-up would
    /// take the deferred answer's place, in front of everyone, so that one goes first; a button's defer shows
    /// nothing, and what it calls its original response is the card clicked.
    /// </summary>
    protected async Task RefuseAsync(string text)
    {
        if (!Context.Interaction.HasResponded)
        {
            await RespondAsync(text, ephemeral: true, allowedMentions: AllowedMentions.None);
            return;
        }
        if (Context.Interaction is not (SocketMessageComponent or SocketModal { Message: not null })) await DeleteOriginalResponseAsync();
        await FollowupAsync(text, ephemeral: true, allowedMentions: AllowedMentions.None);
    }

    /// <summary>
    /// Refuses anyone but the owner, as the first answer: true when refused (the caller returns). With
    /// <paramref name="onServer"/>, a private message too. The check stays the plain <c>OwnerId</c> comparison
    /// (CLAUDE.md, Authorization).
    /// </summary>
    protected async Task<bool> RefuseUnlessOwnerAsync(bool onServer = false)
    {
        var refusal = Context.User.Id != AvailabilityService.OwnerId ? SessionPermissions.OwnerOnlyText
            : onServer && Context.Guild is null ? "Sur un serveur, pas en message privé."
            : null;
        if (refusal is null) return false;
        await RespondAsync(refusal, ephemeral: true);
        return true;
    }

    /// <summary>Refuses anyone not <see cref="SessionPermissions.IsStaff"/>, as the first answer: true when refused.</summary>
    protected async Task<bool> RefuseUnlessStaffAsync()
    {
        if (SessionPermissions.IsStaff(Context.User)) return false;
        await RespondAsync(SessionPermissions.StaffOnlyText, ephemeral: true);
        return true;
    }

    /// <summary>
    /// The numbers a custom-id carries (« poll:vote:12:3 »: 12 and 3). When one isn't a number, refuses
    /// with <paramref name="refusal"/> as the first answer and gives null, so a handler opens with
    /// <c>if (await IdsOrRefuseAsync("Sondage invalide.", pollIdStr) is not [var pollId]) return;</c>
    /// </summary>
    protected async Task<int[]?> IdsOrRefuseAsync(string refusal, params string[] parts)
    {
        var ids = new int[parts.Length];
        for (var i = 0; i < parts.Length; i++)
        {
            if (int.TryParse(parts[i], out ids[i])) continue;
            await RespondAsync(refusal, ephemeral: true);
            return null;
        }
        return ids;
    }

    private const string ModalLost = "Bon, la blague a mangé ton formulaire. Relance la commande, promis je recommence pas (˶ᵔ ᵕ ᵔ˶)";

    protected override async Task<IUserMessage> GetOriginalResponseAsync(RequestOptions? options = null) =>
        Prank is { Original: { } original } ? original : await base.GetOriginalResponseAsync(options);

    protected override async Task DeleteOriginalResponseAsync()
    {
        if (Prank is not { } prank)
        {
            await base.DeleteOriginalResponseAsync();
            return;
        }
        // Nothing sent yet (a refusal after a defer): there is nothing to take back, and the joke stays.
        if (prank.Original is { } original)
        {
            prank.Original = null;
            await original.DeleteAsync();
        }
    }
}
