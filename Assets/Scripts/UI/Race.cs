// Think Fuel: puzzle races (race.lua). Both players get the same puzzle (game + seed); each solves it once, whenever
// they like, on the normal puzzle screen. Hints add 30 seconds; Four Groups mistakes add their usual penalty. The server
// starts your clock the first time you open the race, so leaving and coming back keeps counting.
using System;
using ThinkFuel.Core;
using ThinkFuel.Online;
using UnityEngine;

namespace ThinkFuel.UI
{
    public partial class App
    {
        const int RaceHintSeconds = 30;
        RaceGame racing;      // the race on the puzzle screen right now (null otherwise; Show clears it)
        RaceGame raceNext;    // handed to StartPuzzle
        int raceHints;

        async void OpenRace(RaceGame r)
        {
            if (r.Over || !r.your_turn) { RaceResult(r); return; }
            var started = await ServerLink.RaceStart(r.id);
            if (started == null) { Toast(ServerLink.LastError ?? "Couldn't start the race"); return; }
            if (!started.started) { Toast("Couldn't start the race"); return; }
            raceNext = started;
            if (started.elapsed < 1000)
            {
                string who = r.open ? "the first player to join" : r.opponent_name;
                Toast("Go! Same puzzle as " + who + ". Fastest time wins.");
            }
            else Toast("Your clock is still running!");
            StartPuzzle(Daily.Create(started.game, started.seed), false, -1);
        }

        async void RaceSolved(int secs)
        {
            var r = racing; racing = null;
            P.Credits++; Save();
            Sfx.Play("puzzle_solve");
            AddFuel(FuelPuzzle);
            var done = await ServerLink.RaceSubmit(r.id, Math.Max(1, secs), raceHints);
            if (done == null) { Toast(ServerLink.LastError ?? "Couldn't send your time"); GoTab("friends"); return; }
            raceGames = null;
            Burst(done.Over ? (done.you_won ? "VICTORY!" : done.Draw ? "TIE!" : "SOLVED!") : "SOLVED!", () => RaceResult(done));
        }

        void RaceResult(RaceGame r)
        {
            Show(() =>
            {
                RectTransform body;
                string game = TypeNames.ContainsKey(r.game) ? TypeNames[r.game] : r.game;
                Titled("Race · " + game, r.open ? "Waiting for someone to join" : "vs. " + r.opponent_name, Theme.Friends, out body);
                var list = ScrollList(body);
                K.TextButton(Row(list, 50), "‹ Back to PvP", Theme.Panel, Theme.Ink, () => GoTab("friends"), 18);
                string headline = r.Over ? (r.result == "cancelled" ? "CANCELLED" : r.Draw ? "A TIE!" : r.you_won ? "YOU WIN!" : "THEY WIN") : r.your_turn ? "YOUR TURN" : "WAITING";
                var h = K.Inked(K.Label(Row(list, 70), headline, Theme.Display, 48, r.you_won ? Theme.Yellow : Theme.Ink, TextAnchor.MiddleCenter, true), 4, Theme.Pow);
                PersonRow(list, "You", r.your_score >= 0 ? Clock(r.your_score) : r.your_turn ? "Not raced yet" : "-", null, Color.clear, null, null, Color.clear, null);
                string them = r.open ? "Opponent" : r.opponent_name;
                PersonRow(list, them, r.their_score >= 0 ? Clock(r.their_score) : r.they_done ? "Finished · time shown once you're done" : r.open ? "Nobody yet" : "Not raced yet", null, Color.clear, null, null, Color.clear, null);
                if (r.result == "timeout") Note(list, "Time ran out: 72 hours after the first finish.", 40);
                if (!r.Over && r.your_turn) K.TextButton(Row(list, 64), "Start racing", Theme.Pow, Theme.Ink, () => OpenRace(r), 24);
                if (r.Over && !r.open)
                    K.TextButton(Row(list, 60), "Rematch: new " + game + " race", Theme.Friends, Theme.Ink, async () =>
                    {
                        var nr = await ServerLink.RaceCreate(r.game, r.opponent_id);
                        if (nr == null) { Toast(ServerLink.LastError ?? "Couldn't start the rematch"); return; }
                        OpenRace(nr);
                    }, 20);
                Note(list, "Hints add " + RaceHintSeconds + " seconds each. Your opponent's time stays hidden until you've raced.", 50);
            }, "friends");
        }
    }
}
