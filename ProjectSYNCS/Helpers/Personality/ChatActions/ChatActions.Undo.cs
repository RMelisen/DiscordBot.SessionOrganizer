using System.Text.RegularExpressions;

namespace ProjectSYNCS.Helpers;

// Taking back her last chat action (ChatActionKind.Undo): « annule ça », « non annule », « reviens en
// arrière », « c'est pas ce que je voulais ». What it undoes is the caller's (ChatterService keeps the
// last action of each person for a few minutes); this only reads that it was asked.
public static partial class ChatActions
{
    // The whole message: an undo is said alone, give or take a « non », an « oups » and politeness.
    // « annule la session », « annule mon rappel » are read before this, and name what they cancel.
    [GeneratedRegex(@"^(?:(?:non|nan|oups|oula|oulah|oh|ah|ah non|euh|attends|attend|mince|zut|merde|hop|stop|non non|laisse tomber|laisse|en fait|finalement|je me suis trompe|je me suis trompee|je me suis plante|je me suis plantee|c etait une erreur|erreur|pardon)\s+)*(?:(?:annule|annules|annuler|defais|defait|defaire|retire|enleve)(?:\s+(?:ca|tout|tout ca|ca aussi|tout ce que tu viens de faire|tout ce que t as fait|tout ce que tu as fait|ce que tu viens de faire|ce que t as fait|ce que tu as fait|ce que tu viens de noter|ce que t as note|ton dernier truc|le dernier truc|la derniere action|ta derniere action))?|reviens en arriere|retour en arriere|retour arriere|undo|ctrl z|c est pas ce que je voulais|c etait pas ce que je voulais|c est pas ce que j ai demande|c est pas ce que je t ai demande|c est pas ca que je voulais|c est pas ca que j ai demande|tu t es trompee|tu t es plantee|tu as mal compris|t as mal compris|mauvaise manip)(?:\s+(?:stp|svp|s il te plait|steuplait|vite|merci|annule|annule ca|syncs?|enfin|pardon|desole|desolee|alors|c etait une erreur|je me suis trompe|je me suis trompee|erreur))*$",
        RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex UndoRegex();

    /// <summary>« annule ça », « reviens en arrière »: her last action for them, taken back. Folded text.</summary>
    private static bool IsUndo(string text) => UndoRegex().IsMatch(text);
}
