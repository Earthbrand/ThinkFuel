// Think Fuel: checking the player's name with the server.
// Names are unique. A name that looks offensive isn't used: the player can pick another one or send it for
// approval (it then shows as E******* to others until approved). A rejected name has to be changed.
// A player who deleted their account and comes back is offered their old name, held for 6 months.
using System;
using System.Threading.Tasks;
using ThinkFuel.Online;
using UnityEngine;

namespace ThinkFuel.UI
{
    public partial class App
    {
        /// <summary>Run after connecting: offers a returning player's old name, applies approvals, and sends the name if it changed.</summary>
        async Task CheckName()
        {
            var st = await ServerLink.NameStatus();
            if (st == null) return;
            switch (st.status)
            {
                case "reclaim": AskReclaim(st.name); return;
                case "rejected": NameRejected(st.name); return;
                case "pending": return;
            }
            if (st.approved) Toast("Your name “" + st.name + "” was approved!");
            string want = P.PlayerName;
            if (string.IsNullOrEmpty(want))
            {
                if (!string.IsNullOrEmpty(st.name)) { P.PlayerName = st.name; Save(); }
            }
            else if (want != st.name) await ApplyName(want, false);
        }

        /// <summary>From the hero picker: sends the new name right away.</summary>
        async void ApplyNameNow(string name) { await ApplyName(name, true); }

        async Task ApplyName(string name, bool fromPicker)
        {
            var r = await ServerLink.SetName(name);
            if (r == null) { if (fromPicker) Toast(ServerLink.LastError ?? "Couldn't save your name online"); return; }
            switch (r.status)
            {
                case "ok":
                    if (P.PlayerName != r.name) { P.PlayerName = r.name; Save(); UpdateHud(); }
                    break;
                case "flagged": NameFlagged(name); break;
                case "taken": NameTaken(name); break;
                case "rejected": NameRejected(name); break;
            }
        }

        static string Hidden(string name)
        {
            if (string.IsNullOrEmpty(name) || name.Length <= 1) return "*";
            return name.Substring(0, 1) + new string('*', name.Length - 1);
        }

        void ChangeName()
        {
            CloseDialog();
            draftName = null;
            Show(HeroPicker, "");
            Toast("Pick a new name, then tap Save hero");
        }

        void NameFlagged(string name)
        {
            Dialog("CHECK THAT NAME", "“" + name + "” might break our name rules. Pick a different name, or send it to us to approve. " +
                "Until it's approved, other players see it as " + Hidden(name) + ".",
                new[] { "CHANGE NAME", "SEND FOR APPROVAL" },
                new Action[] { ChangeName, () => { CloseDialog(); SubmitName(name); } },
                new[] { Theme.Pow, Theme.Panel });
        }

        async void SubmitName(string name)
        {
            var r = await ServerLink.SubmitName(name);
            if (r == null) { Toast(ServerLink.LastError ?? "Couldn't send it"); return; }
            if (r.status == "taken") { NameTaken(name); return; }
            P.PlayerName = name; Save(); UpdateHud();
            Toast("Sent for approval. Others see " + r.name + " until then.");
        }

        void NameTaken(string name)
        {
            Dialog("NAME TAKEN", "Another player already has “" + name + "”. Please pick a different name.",
                new[] { "CHANGE NAME" }, new Action[] { ChangeName }, new[] { Theme.Pow });
        }

        void NameRejected(string name)
        {
            Dialog("NAME NOT APPROVED", "Sorry, “" + name + "” wasn't approved. Please pick a different name.",
                new[] { "CHANGE NAME" }, new Action[] { ChangeName }, new[] { Theme.Pow });
        }

        void AskReclaim(string name)
        {
            Dialog("WELCOME BACK", "Your old name “" + name + "” is still saved for you. Do you want it back?",
                new[] { "YES, IT'S MINE", "NO, LET IT GO" },
                new Action[] { () => { CloseDialog(); Reclaim(true); }, () => { CloseDialog(); Reclaim(false); } },
                new[] { Theme.Pow, Theme.Panel });
        }

        async void Reclaim(bool yes)
        {
            var r = await ServerLink.ReclaimName(yes);
            if (r == null) { Toast(ServerLink.LastError ?? "Couldn't do that right now"); return; }
            if (yes)
            {
                P.PlayerName = r.name; Save(); UpdateHud();
                Toast("Welcome back, " + r.name + "!");
                if (currentScreen == (Action)HeroPicker) { draftName = r.name; Show(HeroPicker, ""); }
            }
            else await CheckName();
        }
    }
}
