namespace XHeroS.Core
{
    /// <summary>
    /// The two languages of the game. Every text is written once as "English|Türkçe"; T picks the half to show.
    /// Data keeps both halves and picks when it is read, so the language can change while the game runs.
    /// </summary>
    public static class Lang
    {
        /// <summary>Per thread, so the tests can read both languages side by side. The game only has one.</summary>
        [System.ThreadStatic] public static bool Turkish;
        public static string T(string both)
        {
            if (both == null) return null;
            int i = both.IndexOf('|'); return i < 0 ? both : Turkish ? both.Substring(i + 1) : both.Substring(0, i);
        }
        /// <summary>How numbers are written: 1,234.5 or 1.234,5.</summary>
        public static System.IFormatProvider Culture { get { return Turkish ? Tr : System.Globalization.NumberFormatInfo.InvariantInfo; } }
        static readonly System.Globalization.NumberFormatInfo Tr = new System.Globalization.NumberFormatInfo { NumberDecimalSeparator = ",", NumberGroupSeparator = "." };
        /// <summary>"1 turns" becomes "1 turn". Numbers are joined to words in many places; the screen puts it right once.</summary>
        public static string One(string s) { return Turkish || s == null || s.IndexOf('1') < 0 ? s : Single.Replace(s, "1 $1"); }
        static readonly System.Text.RegularExpressions.Regex Single = new System.Text.RegularExpressions.Regex(@"(?<![\d.,+-])1 (turn|star|battle|summon|piece|point|stage|champion|time|hour)s\b");
        public static string Lower(string s) { return Turkish ? s.Replace('I', 'ı').Replace('İ', 'i').ToLowerInvariant() : s.ToLowerInvariant(); }
    }
}
