using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediaBrowser.Controller.Session;
using Microsoft.Extensions.Logging;

namespace Emby.Plugin.SmartLists.Notifications
{
    /// <summary>
    /// Tells a user's open Emby clients that one of their smart playlists has just been rebuilt, so a home screen row that shows it reloads
    /// at once. Emby's clients reload a row only when the server says its items changed; a refresh that finishes a few seconds after the
    /// "played" event otherwise leaves the row stale until the app is restarted. Sent as the same <c>LibraryChanged</c> message Emby itself
    /// sends, which the clients already understand. Fire and forget: a failure is logged and never reaches a refresh.
    /// </summary>
    public sealed class HomeRowRefreshNotifier
    {
        private static ISessionManager? _sessions;
        private static ILogger? _logger;

        private HomeRowRefreshNotifier()
        {
        }

        /// <summary>Gets or sets a value indicating whether clients are told about rebuilt playlists. On by default.</summary>
        public static bool Enabled { get; set; } = true;

        /// <summary>
        /// Connects the notifier to Emby's session manager.
        /// </summary>
        /// <param name="sessions">Emby's session manager.</param>
        /// <param name="logger">The logger.</param>
        public static void Initialize(ISessionManager sessions, ILogger logger)
        {
            _sessions = sessions;
            _logger = logger;
        }

        /// <summary>
        /// Builds the <c>LibraryChanged</c> payload for a playlist whose members changed from <paramref name="before"/> to <paramref name="after"/>,
        /// or null when nothing a client could show has changed.
        /// </summary>
        /// <param name="listId">Internal id of the playlist.</param>
        /// <param name="before">Member ids before the rebuild, in order.</param>
        /// <param name="after">Member ids after the rebuild, in order.</param>
        /// <returns>The payload, or null.</returns>
        public static LibraryChangedPayload? BuildPayload(long listId, IReadOnlyList<long> before, IReadOnlyList<long> after)
        {
            ArgumentNullException.ThrowIfNull(before);
            ArgumentNullException.ThrowIfNull(after);

            if (before.SequenceEqual(after))
            {
                return null;
            }

            var list = listId.ToString(CultureInfo.InvariantCulture);
            var removed = before.Except(after).Select(Text).ToList();
            var added = after.Except(before).Select(Text).ToList();

            var payload = new LibraryChangedPayload();
            payload.ItemsUpdated.Add(list);
            payload.ItemsRemoved.AddRange(removed);
            payload.ItemsAdded.AddRange(added);

            // A row that shows one container ignores added/removed items unless that container is named.
            if (added.Count > 0)
            {
                payload.FoldersAddedTo.Add(list);
            }

            if (removed.Count > 0)
            {
                payload.FoldersRemovedFrom.Add(list);
            }

            return payload;
        }

        /// <summary>
        /// Sends the change to the owner's sessions without waiting.
        /// </summary>
        /// <param name="ownerUserInternalId">Internal id of the user who owns the playlist.</param>
        /// <param name="listId">Internal id of the playlist.</param>
        /// <param name="before">Member ids before the rebuild.</param>
        /// <param name="after">Member ids after the rebuild.</param>
        public static void NotifyPlaylistChanged(long ownerUserInternalId, long listId, IReadOnlyList<long> before, IReadOnlyList<long> after)
        {
            var sessions = _sessions;
            if (!Enabled || sessions == null)
            {
                return;
            }

            var payload = BuildPayload(listId, before, after);
            if (payload == null)
            {
                return;
            }

            _ = Task.Run(async () =>
            {
                try
                {
                    await sessions.SendMessageToUserSessions(new[] { ownerUserInternalId }, "LibraryChanged", payload, CancellationToken.None).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    _logger?.LogWarning("A home row refresh message could not be sent: {Reason}", ex.GetType().Name + " " + ex.Message);
                }
            });
        }

        private static string Text(long id) => id.ToString(CultureInfo.InvariantCulture);

        /// <summary>The fields of Emby's <c>LibraryChanged</c> message that the clients read.</summary>
        public sealed class LibraryChangedPayload
        {
            public List<string> ItemsAdded { get; } = new List<string>();

            public List<string> ItemsUpdated { get; } = new List<string>();

            public List<string> ItemsRemoved { get; } = new List<string>();

            public List<string> FoldersAddedTo { get; } = new List<string>();

            public List<string> FoldersRemovedFrom { get; } = new List<string>();

            public List<string> CollectionFolders { get; } = new List<string>();
        }
    }
}
