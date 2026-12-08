using Discord;
using Discord.Interactions;
using Microsoft.Extensions.Logging;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Commands;

// /debug message delete · react: her own messages, by link. A group, not two top-level entries:
// /debug is at Discord's 25, and folding these two made room for /debug garden.
public partial class DebugModule
{
    [Group("message", "Mes messages, par leur lien : en supprimer un, y réagir")]
    public class MessageModule : SyncsModuleBase
    {
        private readonly ILogger<DebugModule> _logger;

        public MessageModule(ILogger<DebugModule> logger)
        {
            _logger = logger;
        }

        // Takes down one of her own messages — a misfire, a line that landed badly, a /debug tell typo.
        // Only hers: deleting someone else's would make this a moderation tool, which /debug is not.
        [SlashCommand("delete", "Supprimer un de mes messages, par son lien")]
        public async Task DeleteAsync(
            [Summary("message", "Lien du message à supprimer (clic droit → Copier le lien du message)")]
            string message)
        {
            if (Context.User.Id != AvailabilityService.OwnerId)
            {
                await RespondAsync("Seul Rodhengard peut utiliser cette commande.", ephemeral: true);
                return;
            }

            await DeferAsync(ephemeral: true);

            var (channel, target, error) = await ResolveLinkedMessageAsync(Context.Client, message, null);
            if (channel is null || target is null)
            {
                await FollowupAsync(error, ephemeral: true);
                return;
            }

            if (target.Author.Id != Context.Client.CurrentUser.Id)
            {
                await FollowupAsync("Ce message n'est pas de moi — je ne supprime que les miens. ❌", ephemeral: true);
                return;
            }

            try
            {
                await target.DeleteAsync();
                _logger.LogInformation("Owner deleted bot message {MessageId} in channel {ChannelId}.", target.Id, channel.Id);
                await FollowupAsync($"Message supprimé dans {channel.Mention}. 🗑️", ephemeral: true);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to delete bot message {MessageId} in channel {ChannelId}.", target.Id, channel.Id);
                await FollowupAsync($"Impossible de supprimer ce message dans {channel.Mention}. ❌", ephemeral: true);
            }
        }

        // Makes her react to any message, by link — or take her reaction back with `remove`. The emoji
        // arrives as the client typed it: a unicode emoji, or `<:name:id>` for a custom one (picked
        // from the emoji menu). She can only use custom emotes from servers she's in, or her own.
        [SlashCommand("react", "Me faire réagir à un message, par son lien")]
        public async Task ReactAsync(
            [Summary("message", "Lien du message (clic droit → Copier le lien du message)")]
            string message,
            [Summary("emoji", "L'émoji ou l'émote à mettre")]
            [MaxLength(100)]
            string emoji,
            [Summary("remove", "Retirer ma réaction au lieu de l'ajouter")]
            bool remove = false)
        {
            if (Context.User.Id != AvailabilityService.OwnerId)
            {
                await RespondAsync("Seul Rodhengard peut utiliser cette commande.", ephemeral: true);
                return;
            }

            var reaction = EmoteMarkup.Parse(emoji.Trim());
            if (reaction is null)
            {
                await RespondAsync("Il me faut un émoji. ❌", ephemeral: true);
                return;
            }

            await DeferAsync(ephemeral: true);

            var (channel, target, error) = await ResolveLinkedMessageAsync(Context.Client, message, null);
            if (channel is null || target is null)
            {
                await FollowupAsync(error, ephemeral: true);
                return;
            }

            try
            {
                if (remove) await target.RemoveReactionAsync(reaction, Context.Client.CurrentUser);
                else await target.AddReactionAsync(reaction);
                _logger.LogInformation("Owner {Action} reaction {Emoji} on message {MessageId} in channel {ChannelId}.",
                    remove ? "removed" : "added", emoji, target.Id, channel.Id);
                await FollowupAsync(
                    remove ? $"Réaction {emoji} retirée dans {channel.Mention}. ✅" : $"Réaction {emoji} ajoutée dans {channel.Mention}. ✅",
                    ephemeral: true);
            }
            catch (Exception ex)
            {
                // Usually an emoji Discord doesn't know (plain text, a custom emote from a server she's
                // not in) or a missing Add Reactions permission.
                _logger.LogWarning(ex, "Failed to react {Emoji} on message {MessageId} in channel {ChannelId}.", emoji, target.Id, channel.Id);
                await FollowupAsync(
                    $"Discord a refusé : soit ce n'est pas un émoji que je peux utiliser, soit je n'ai pas le droit de réagir dans {channel.Mention}. ❌",
                    ephemeral: true);
            }
        }
    }
}
