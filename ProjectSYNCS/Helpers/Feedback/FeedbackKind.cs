namespace ProjectSYNCS.Helpers;

// Someone passing verdict on the bot itself — "good bot" / "bad bot". Detected
// separately from the mood axes rather than as another cue, because it is a
// verdict on *her*, not a mood, and because folding it into the scoring would
// make "good bot" read as a compliment too and fire two responses at once.
public enum FeedbackKind
{
    None,
    Good,
    Bad,
}
