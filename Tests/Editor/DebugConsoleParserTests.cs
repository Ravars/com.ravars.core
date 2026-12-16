using System.Reflection;
using NUnit.Framework;
using Ravars.Core.UI;

namespace Ravars.Core.Tests.Editor
{
    public class DebugConsoleParserTests
    {
        private static void DummySpawn([ConsoleSuggestion("items")] string item, int amount = 1) { }

        [Test]
        public void ParseArguments_SplitsSimpleTokens()
        {
            var args = DebugConsole.ParseArguments("give gold 100");

            Assert.AreEqual(3, args.Count);
            Assert.AreEqual("give", args[0]);
            Assert.AreEqual("gold", args[1]);
            Assert.AreEqual("100", args[2]);
        }

        [Test]
        public void ParseArguments_PreservesQuotedStrings()
        {
            var args = DebugConsole.ParseArguments("say \"hello ravars world\" 42");

            Assert.AreEqual(3, args.Count);
            Assert.AreEqual("say", args[0]);
            Assert.AreEqual("hello ravars world", args[1]);
            Assert.AreEqual("42", args[2]);
        }

        [Test]
        public void ParseArguments_IgnoresExtraWhitespace()
        {
            var args = DebugConsole.ParseArguments("   help    clear   ");

            Assert.AreEqual(2, args.Count);
            Assert.AreEqual("help", args[0]);
            Assert.AreEqual("clear", args[1]);
        }

        [Test]
        public void ParseArguments_EmptyStringReturnsEmptyList()
        {
            var args = DebugConsole.ParseArguments("");

            Assert.AreEqual(0, args.Count);
        }

        [Test]
        public void AnalyzeInput_DetectsCommandAndArgumentPositions()
        {
            var cmdCtx = DebugConsole.AnalyzeInput("spawn");
            Assert.IsTrue(cmdCtx.IsCompletingCommand);
            Assert.AreEqual("spawn", cmdCtx.CurrentToken);
            Assert.AreEqual(-1, cmdCtx.ActiveArgIndex);

            var arg0Empty = DebugConsole.AnalyzeInput("spawn ");
            Assert.IsFalse(arg0Empty.IsCompletingCommand);
            Assert.AreEqual("spawn", arg0Empty.CommandToken);
            Assert.AreEqual(0, arg0Empty.ActiveArgIndex);
            Assert.AreEqual("", arg0Empty.CurrentToken);
            Assert.AreEqual(6, arg0Empty.TokenStartIndex);

            var arg0Quoted = DebugConsole.AnalyzeInput("spawn \"Iron Sw");
            Assert.IsFalse(arg0Quoted.IsCompletingCommand);
            Assert.AreEqual(0, arg0Quoted.ActiveArgIndex);
            Assert.AreEqual("Iron Sw", arg0Quoted.CurrentToken);
            Assert.AreEqual(6, arg0Quoted.TokenStartIndex);
            Assert.IsTrue(arg0Quoted.IsInsideQuotes);

            var arg1 = DebugConsole.AnalyzeInput("spawn \"Iron Sword\" 2");
            Assert.IsFalse(arg1.IsCompletingCommand);
            Assert.AreEqual(1, arg1.ActiveArgIndex);
            Assert.AreEqual("2", arg1.CurrentToken);
            Assert.AreEqual(19, arg1.TokenStartIndex);
        }

        [Test]
        public void FilterSuggestions_PrioritizesStartsWithBeforeContains()
        {
            var candidates = new[] { "Level1", "Level1.1", "1stFloor", "SubLevel1", "level1" };
            var results = DebugConsole.FilterSuggestions(candidates, "1");

            Assert.AreEqual(4, results.Count);
            Assert.AreEqual("1stFloor", results[0]); // StartsWith comes first
            Assert.AreEqual("Level1", results[1]);   // Contains sorted alphabetically
            Assert.AreEqual("Level1.1", results[2]);
            Assert.AreEqual("SubLevel1", results[3]);
        }

        [Test]
        public void FormatSuggestionToken_WrapsSpacesInQuotes()
        {
            Assert.AreEqual("SwordBlade", DebugConsole.FormatSuggestionToken("SwordBlade"));
            Assert.AreEqual("\"Dispenser Ingot\"", DebugConsole.FormatSuggestionToken("Dispenser Ingot"));
            Assert.AreEqual("\"Already Quoted\"", DebugConsole.FormatSuggestionToken("\"Already Quoted\""));
        }

        [Test]
        public void FormatSignatureHint_HighlightsActiveParameter()
        {
            var method = typeof(DebugConsoleParserTests).GetMethod(nameof(DummySpawn), BindingFlags.NonPublic | BindingFlags.Static);
            var cmd = new DebugConsole.ConsoleCommand("spawntable", "Spawn item", true, method, null, new[] { "st" });

            string hintArg0 = DebugConsole.FormatSignatureHint(cmd, 0);
            Assert.IsTrue(hintArg0.Contains("<color=#FFD166><b><item: string></b></color>"));
            Assert.IsTrue(hintArg0.Contains("[amount: int = 1]"));

            string hintArg1 = DebugConsole.FormatSignatureHint(cmd, 1);
            Assert.IsTrue(hintArg1.Contains("<color=#FFD166><b>[amount: int = 1]</b></color>"));
            Assert.AreEqual(1, cmd.Aliases.Count);
            Assert.AreEqual("st", cmd.Aliases[0]);
        }
    }
}
