using System;
using System.Text;
using UnityEditor;
using UnityEngine;
using OmTouk.Gameplay;

namespace OmTouk.GameplayEditor
{
    public static class CompetitiveProgressVerifier
    {
        [MenuItem("Om Touk/Persistence/Verify Competitive Progress")]
        public static void VerifyMenu()
        {
            RunChecks(batch: false);
        }

        public static void VerifyBatch()
        {
            RunChecks(batch: true);
        }

        public static bool RunChecks(bool batch)
        {
            var sb = new StringBuilder();
            bool ok = true;

            void Check(string label, bool pass, string detail)
            {
                sb.AppendLine($"[{(pass ? "PASS" : "FAIL")}] {label}: {detail}");
                if (!pass) ok = false;
            }

            // 1. First launch without save data.
            var mem = new InMemoryProgressStorage();
            var service = new CompetitiveProgressService(mem);
            CompetitiveProgressSnapshot empty = service.Load();
            Check("First launch defaults",
                !empty.HasBestTime && !empty.HasLastRace
                && empty.LastPosition == 0 && empty.RacesCompleted == 0 && empty.TotalCoins == 0
                && empty.FormatBestTime() == "--:--.--"
                && empty.FormatLastRaceTime() == "--:--.--"
                && empty.FormatLastPosition() == "—",
                $"best={empty.FormatBestTime()}, last={empty.FormatLastRaceTime()}, pos={empty.FormatLastPosition()}, races={empty.RacesCompleted}, coins={empty.TotalCoins}");

            // 2. First valid competitive completion saves all fields.
            var first = service.TryCommitRaceResult(new RaceCompletionSubmission(
                "run-1", RaceMode.Competitive, 100.50f, 2, 4, 12));
            Check("First valid race saves record",
                first.WasSaved && first.IsNewBest && first.IsFirstRecord
                && first.Snapshot.HasBestTime && Mathf.Abs(first.Snapshot.BestTimeSeconds - 100.50f) < 0.001f
                && Mathf.Abs(first.Snapshot.LastRaceTimeSeconds - 100.50f) < 0.001f
                && first.Snapshot.LastPosition == 2
                && first.Snapshot.RacesCompleted == 1
                && first.Snapshot.TotalCoins == 12,
                $"saved={first.WasSaved}, best={first.Snapshot.FormatBestTime()}, pos={first.Snapshot.FormatLastPosition()}, races={first.Snapshot.RacesCompleted}, coins={first.Snapshot.TotalCoins}");

            // 3. Duplicate run ID cannot double-credit.
            var dup = service.TryCommitRaceResult(new RaceCompletionSubmission(
                "run-1", RaceMode.Competitive, 100.50f, 2, 4, 12));
            Check("Duplicate run blocked",
                !dup.WasSaved && dup.RejectReason == ProgressRejectReason.DuplicateRun
                && dup.Snapshot.RacesCompleted == 1 && dup.Snapshot.TotalCoins == 12,
                $"reason={dup.RejectReason}, races={dup.Snapshot.RacesCompleted}, coins={dup.Snapshot.TotalCoins}");

            // 4. Slower and equal completed races do not overwrite best time, but update other fields.
            var slower = service.TryCommitRaceResult(new RaceCompletionSubmission(
                "run-2", RaceMode.Competitive, 120.25f, 3, 4, 8));
            var tie = service.TryCommitRaceResult(new RaceCompletionSubmission(
                "run-3", RaceMode.Competitive, 100.50f, 1, 4, 5));
            Check("Slower and equal races preserve best time",
                slower.WasSaved && !slower.IsNewBest && !slower.IsFirstRecord
                && tie.WasSaved && !tie.IsNewBest && !tie.IsFirstRecord
                && Mathf.Abs(tie.Snapshot.BestTimeSeconds - 100.50f) < 0.001f
                && Mathf.Abs(tie.Snapshot.LastRaceTimeSeconds - 100.50f) < 0.001f
                && tie.Snapshot.LastPosition == 1
                && tie.Snapshot.RacesCompleted == 3
                && tie.Snapshot.TotalCoins == 25,
                $"best={tie.Snapshot.FormatBestTime()}, last={tie.Snapshot.FormatLastRaceTime()}, pos={tie.Snapshot.FormatLastPosition()}, races={tie.Snapshot.RacesCompleted}, coins={tie.Snapshot.TotalCoins}");

            // 5. Practice and invalid submissions do not save.
            var practice = service.TryCommitRaceResult(new RaceCompletionSubmission(
                "run-p", RaceMode.Practice, 50f, 1, 4, 99));
            var zeroTime = service.TryCommitRaceResult(new RaceCompletionSubmission(
                "run-z", RaceMode.Competitive, 0f, 1, 4, 10));
            var nanTime = service.TryCommitRaceResult(new RaceCompletionSubmission(
                "run-nan", RaceMode.Competitive, float.NaN, 1, 4, 10));
            var infTime = service.TryCommitRaceResult(new RaceCompletionSubmission(
                "run-inf", RaceMode.Competitive, float.PositiveInfinity, 1, 4, 10));
            var badPos = service.TryCommitRaceResult(new RaceCompletionSubmission(
                "run-pos", RaceMode.Competitive, 80f, 0, 4, 10));
            var olderDup = service.TryCommitRaceResult(new RaceCompletionSubmission(
                "run-1", RaceMode.Competitive, 50f, 1, 4, 99));
            Check("Practice, invalid metrics, and older duplicate rejected",
                !practice.WasSaved && practice.RejectReason == ProgressRejectReason.NotCompetitive
                && !zeroTime.WasSaved && zeroTime.RejectReason == ProgressRejectReason.InvalidTime
                && !nanTime.WasSaved && nanTime.RejectReason == ProgressRejectReason.InvalidTime
                && !infTime.WasSaved && infTime.RejectReason == ProgressRejectReason.InvalidTime
                && !badPos.WasSaved && badPos.RejectReason == ProgressRejectReason.InvalidPosition
                && !olderDup.WasSaved && olderDup.RejectReason == ProgressRejectReason.DuplicateRun
                && service.Snapshot.RacesCompleted == 3 && service.Snapshot.TotalCoins == 25,
                $"races={service.Snapshot.RacesCompleted}, coins={service.Snapshot.TotalCoins}");

            // 6. Simulated relaunch restores values and faster run reports NewBest (not FirstRecord), keeping all runs visible.
            var relaunched = new CompetitiveProgressService(mem);
            CompetitiveProgressSnapshot restored = relaunched.Load();
            var faster = relaunched.TryCommitRaceResult(new RaceCompletionSubmission(
                "run-4", RaceMode.Competitive, 91.15f, 1, 4, 10));
            var afterRelaunchCheck = new CompetitiveProgressService(mem).Load();
            Check("Relaunch restores records and recent runs, and faster run updates best as NEW BEST",
                restored.RacesCompleted == 3 && restored.TotalCoins == 25
                && restored.RecentRuns.Count == 3
                && faster.WasSaved && faster.IsNewBest && !faster.IsFirstRecord
                && Mathf.Abs(faster.Snapshot.BestTimeSeconds - 91.15f) < 0.001f
                && faster.Snapshot.RacesCompleted == 4
                && faster.Snapshot.TotalCoins == 35
                && afterRelaunchCheck.RecentRuns.Count == 4
                && afterRelaunchCheck.RecentRuns[0].raceNumber == 4
                && afterRelaunchCheck.RecentRuns[1].raceNumber == 3
                && afterRelaunchCheck.RecentRuns[2].raceNumber == 2
                && afterRelaunchCheck.RecentRuns[3].raceNumber == 1
                && afterRelaunchCheck.RecentRuns[3].wasNewBest,
                $"restoredRuns={restored.RecentRuns.Count}, afterRuns={afterRelaunchCheck.RecentRuns.Count}, newBest={faster.Snapshot.FormatBestTime()}, isFirst={faster.IsFirstRecord}");

            // 6b. Legacy v1 payload without recentRuns keeps existing summary totals intact.
            var legacyStorage = new InMemoryProgressStorage();
            legacyStorage.Write("{\"schemaVersion\":1,\"hasBestTime\":true,\"bestTimeSeconds\":96.98,\"hasLastRace\":true,\"lastRaceTimeSeconds\":96.98,\"lastPosition\":1,\"racesCompleted\":3,\"totalCoins\":60,\"lastCommittedRunId\":\"legacy-3\"}");
            CompetitiveProgressSnapshot legacy = new CompetitiveProgressService(legacyStorage).Load();
            Check("Legacy v1 save without recentRuns preserves summary totals",
                legacy.HasBestTime && legacy.RacesCompleted == 3 && legacy.TotalCoins == 60 && legacy.RecentRuns.Count == 0,
                $"best={legacy.FormatBestTime()}, races={legacy.RacesCompleted}, coins={legacy.TotalCoins}, runs={legacy.RecentRuns.Count}");

            // 7. Corrupted JSON falls back cleanly.
            var corruptStorage = new InMemoryProgressStorage();
            corruptStorage.Write("{not valid json");
            var corruptService = new CompetitiveProgressService(corruptStorage);
            CompetitiveProgressSnapshot sanitized = corruptService.Load();
            Check("Corrupted payload falls back to defaults",
                !sanitized.HasBestTime && sanitized.RacesCompleted == 0 && sanitized.TotalCoins == 0,
                $"best={sanitized.FormatBestTime()}, races={sanitized.RacesCompleted}, coins={sanitized.TotalCoins}");

            // 8. Real PlayerPrefs offline round-trip on an isolated temporary key.
            string tempKey = "OmTouk.CompetitiveProgress.Verify." + Guid.NewGuid().ToString("N");
            try
            {
                var ppWriter = new CompetitiveProgressService(new PlayerPrefsProgressStorage(tempKey));
                var committed = ppWriter.TryCommitRaceResult(new RaceCompletionSubmission(
                    "pp-run-1", RaceMode.Competitive, 88.42f, 1, 4, 14));

                var ppReader = new CompetitiveProgressService(new PlayerPrefsProgressStorage(tempKey));
                CompetitiveProgressSnapshot readBack = ppReader.Load();

                var ppDup = ppReader.TryCommitRaceResult(new RaceCompletionSubmission(
                    "pp-run-1", RaceMode.Competitive, 88.42f, 1, 4, 14));

                Check("PlayerPrefs round-trip persists and blocks duplicate after reload",
                    committed.WasSaved && readBack.HasBestTime
                    && Mathf.Abs(readBack.BestTimeSeconds - 88.42f) < 0.001f
                    && readBack.LastPosition == 1
                    && readBack.RacesCompleted == 1
                    && readBack.TotalCoins == 14
                    && readBack.RecentRuns.Count == 1
                    && readBack.RecentRuns[0].raceNumber == 1
                    && !ppDup.WasSaved && ppDup.RejectReason == ProgressRejectReason.DuplicateRun,
                    $"best={readBack.FormatBestTime()}, pos={readBack.FormatLastPosition()}, races={readBack.RacesCompleted}, coins={readBack.TotalCoins}, runs={readBack.RecentRuns.Count}, dupBlocked={!ppDup.WasSaved}");
            }
            finally
            {
                PlayerPrefs.DeleteKey(tempKey);
                PlayerPrefs.Save();
            }

            sb.AppendLine(ok ? "RESULT: ALL CHECKS PASSED" : "RESULT: FAILURES PRESENT");
            Debug.Log("[OmTouk.Persistence]\n" + sb);
            if (batch) EditorApplication.Exit(ok ? 0 : 1);
            return ok;
        }
    }
}
