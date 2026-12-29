namespace ResolverMaster.Core.Localization
{
    /// <summary>
    /// Every Core text key used by code. The validator checks that each constant here exists in every language,
    /// so new UI text = new constant + one line per language file (Resources/Localization/&lt;code&gt;/core.txt).
    /// </summary>
    public static class LocKeys
    {
        public const string AppTitle = "app.title";

        // ErNa-019: tutorials (introduction to the 3 modes, "How to play" of each game)
        public const string TutorialSkip = "tutorial.skip";
        public const string TutorialStart = "tutorial.start";
        public const string TutorialHowToPlay = "tutorial.how_to_play";
        public const string TutorialReview = "tutorial.review";
        public const string TutorialWelcomeTitle = "tutorial.welcome.title";
        public const string TutorialWelcomeText = "tutorial.welcome.text";
        public const string TutorialStoryText = "tutorial.story.text";
        public const string TutorialStoryHint = "tutorial.story.hint";
        public const string TutorialChallengeText = "tutorial.challenge.text";
        public const string TutorialChallengeLives = "tutorial.challenge.lives";
        public const string TutorialChallengeScore = "tutorial.challenge.score";
        public const string TutorialDailyText = "tutorial.daily.text";
        public const string TutorialDailyScore = "tutorial.daily.score";
        public const string TutorialReadyTitle = "tutorial.ready.title";
        public const string TutorialReadyText = "tutorial.ready.text";
        /// <summary>The title of the daily challenge page (the mode's name).</summary>
        public const string TutorialDailyTitle = "tutorial.daily.title";
        /// <summary>The big Home button: "GIOCA!" / "PLAY!".</summary>
        public const string HomePlay = "home.play";
        public const string GameComingSoon = "game.status.coming_soon";

        public const string ModeTitle = "mode.title";
        public const string ModeStory = "mode.story";
        public const string ModeStoryDesc = "mode.story.desc";
        public const string ModeChallenge = "mode.challenge";
        public const string ModeChallengeDesc = "mode.challenge.desc";
        /// <summary>ErNa-017: the Challenge card: one short line on what it is.</summary>
        public const string ModeChallengeTagline = "mode.challenge.tagline";
        /// <summary>ErNa-017: no record yet: an invitation.</summary>
        public const string ModeChallengeFirst = "mode.challenge.first";
        /// <summary>ErNa-017: "Resume: level {0} · {1} stars".</summary>
        public const string ModeChallengeResume = "mode.challenge.resume";
        public const string ModePlaceholder = "mode.placeholder";

        public const string SettingsTitle = "settings.title";
        public const string SettingsLanguage = "settings.language";
        /// <summary>ErNa-010: the effects (was "Sound") and the music, two switches.</summary>
        public const string SettingsSound = "settings.sound";
        public const string SettingsMusic = "settings.music";
        public const string SettingsVibration = "settings.vibration";
        /// <summary>ErNa-013: "Privacy options" (only when the consent SDK requires it).</summary>
        public const string SettingsPrivacy = "settings.privacy";
        public const string CommonOn = "common.on";
        public const string CommonOff = "common.off";

        /// <summary>"Story · Chapters" (chapter list subtitle).</summary>
        public const string ChaptersSubtitle = "chapters.subtitle";
        /// <summary>"{0}/{1}" stars of a chapter.</summary>
        public const string ChaptersStars = "chapters.stars";
        /// <summary>"Chapter {0}".</summary>
        public const string LevelsChapter = "levels.chapter";
        /// <summary>"Chapter {0} · stars {1}/{2}" (level grid subtitle).</summary>
        public const string LevelsSubtitle = "levels.subtitle";
        /// <summary>"Level {0}".</summary>
        public const string GameLevel = "game.level";
        /// <summary>"Moves {0} · min {1}".</summary>
        public const string GameMoves = "game.moves";
        public const string WinTitle = "win.title";
        /// <summary>"Moves: {0}   Minimum: {1}".</summary>
        public const string WinMoves = "win.moves";
        public const string WinMovesStory = "win.moves.story";
        public const string WinRetry = "win.retry";
        public const string WinNext = "win.next";
        public const string WinLevels = "win.levels";

        // ErNa-007: rewarded ads (test version)
        public const string AdTestTitle = "ad.test.title";
        /// <summary>"Wait {0} s..."</summary>
        public const string AdTestWait = "ad.test.wait";
        public const string AdTestReady = "ad.test.ready";
        public const string AdTestClosed = "ad.test.closed";
        /// <summary>ErNa-013: a real ad is not ready or could not be shown.</summary>
        public const string AdNotAvailable = "ad.not_available";
        /// <summary>ErNa-017: the ad was closed before the end: no reward.</summary>
        public const string AdNotCompleted = "ad.not_completed";

        // ErNa-020: the confirmation popup before every rewarded ad (one title and one sentence per use, see RewardedAdUses)
        public const string AdConfirmWatch = "ad.confirm.watch";
        public const string AdConfirmCancel = "ad.confirm.cancel";
        public const string AdConfirmTitleHint = "ad.confirm.hint.title";
        public const string AdConfirmTextHint = "ad.confirm.hint.text";
        public const string AdConfirmTitleContinue = "ad.confirm.continue.title";
        public const string AdConfirmTextContinue = "ad.confirm.continue.text";
        public const string AdConfirmTitleChange = "ad.confirm.change.title";
        public const string AdConfirmTextChange = "ad.confirm.change.text";
        public const string AdConfirmTitleDaily = "ad.confirm.daily.title";
        public const string AdConfirmTextDaily = "ad.confirm.daily.text";

        // ErNa-007: Challenge
        /// <summary>"Challenge · Level {0}".</summary>
        public const string ChallengeLevel = "challenge.level";
        /// <summary>"Moves {0} · min {1} · max {2}".</summary>
        public const string GameMovesMax = "game.moves.max";
        public const string ChallengePause = "challenge.pause";
        /// <summary>"Level {0} · {1} stars" (pause).</summary>
        public const string ChallengeSummary = "challenge.summary";
        public const string ChallengeResume = "challenge.resume";
        public const string ChallengeHome = "challenge.home";
        public const string ChallengeOver = "challenge.over";
        /// <summary>"Stars: {0}".</summary>
        public const string ChallengeStars = "challenge.stars";
        /// <summary>"Levels cleared: {0}".</summary>
        public const string ChallengeLevels = "challenge.levels";
        /// <summary>"Record: {0} stars · {1} levels".</summary>
        public const string ChallengeRecord = "challenge.record";
        public const string ChallengeNewRecord = "challenge.new_record";
        public const string ChallengeNewRun = "challenge.new_run";
        public const string ChallengeConfirmNew = "challenge.confirm_new";
        public const string CommonYes = "common.yes";
        public const string CommonNo = "common.no";
        /// <summary>"Run in progress: level {0} · {1} stars" (mode choice).</summary>
        public const string ModeChallengeRun = "mode.challenge.run";
        /// <summary>ErNa-021: the record rows of a Home card ("Challenge record", "Best streak").</summary>
        public const string HomeRecordChallenge = "home.record.challenge";
        public const string HomeRecordStreak = "home.record.streak";

        // ErNa-008: lifeline, change level, daily challenge
        /// <summary>"Continue" (end of a run, rewarded ad).</summary>
        public const string ChallengeContinue = "challenge.continue";
        /// <summary>"Daily challenge" (end panel title, Home card).</summary>
        public const string DailyTitle = "daily.title";
        /// <summary>"Daily · Level {0}/{1}" (game screen title).</summary>
        public const string DailyLevel = "daily.level";
        /// <summary>Home card status: "To do".</summary>
        public const string DailyToDo = "daily.todo";
        /// <summary>Home card status: "In progress".</summary>
        public const string DailyInProgress = "daily.in_progress";
        /// <summary>Home card status: "Done · {0} stars".</summary>
        public const string DailyDone = "daily.done";
        /// <summary>End panel: "Completed!".</summary>
        public const string DailyCompleted = "daily.completed";
        /// <summary>End panel: "Not completed".</summary>
        public const string DailyFailed = "daily.failed";
        /// <summary>"Stars: {0}/{1}".</summary>
        public const string DailyStars = "daily.stars";
        /// <summary>"Streak: {0} · best {1}".</summary>
        public const string DailyStreak = "daily.streak";
        /// <summary>"Level {0}/{1} · {2} stars" (pause).</summary>
        public const string DailySummary = "daily.summary";

        // TJ-001: out of moves (games with no final check)
        /// <summary>Panel title: "Out of moves".</summary>
        public const string ChallengeOutOfMoves = "challenge.out_of_moves";
        /// <summary>"Undo to free moves ({0} undos left) or end the run."</summary>
        public const string ChallengeOutOfMovesHint = "challenge.out_of_moves.hint";
        public const string ChallengeUndo = "challenge.undo";
        /// <summary>"End" (the run is lost).</summary>
        public const string ChallengeEnd = "challenge.end";
        /// <summary>PG-001: "You are stuck" (no solution from here): title, the line of the Story, the line of the Challenge ({0} undos left), Restart.</summary>
        public const string GameStuck = "game.stuck";
        public const string GameStuckHint = "game.stuck.hint";
        public const string ChallengeStuckHint = "challenge.stuck.hint";
        public const string GameRestart = "game.restart";

        // CM-002: daily challenge reminder
        public const string ReminderAskTitle = "reminder.ask.title";
        public const string ReminderAsk1 = "reminder.ask.line1";
        public const string ReminderAsk2 = "reminder.ask.line2";
        public const string ReminderYes = "reminder.ask.yes";
        public const string ReminderNo = "reminder.ask.no";
        public const string SettingsReminder = "settings.reminder";
        public const string ReminderDeniedTitle = "reminder.denied.title";
        public const string ReminderDenied1 = "reminder.denied.line1";
        public const string ReminderDenied2 = "reminder.denied.line2";
        public const string CommonOk = "common.ok";

        // CM-002: forced update
        public const string UpdateTitle = "update.title";
        public const string UpdateLine1 = "update.line1";
        public const string UpdateLine2 = "update.line2";
        public const string UpdateButton = "update.button";

        /// <summary>Language display name key: "language.it", "language.en".</summary>
        public static string LanguageName(Language language) => "language." + LanguageCodes.ToCode(language);
    }
}
