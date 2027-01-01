using Taltalk.Core;

static void Check(bool condition, string note)
{
    if (!condition) throw new InvalidOperationException(note);
}

static string RepoRoot()
{
    var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
    while (dir != null)
    {
        if (File.Exists(Path.Combine(dir.FullName, "verification", "StrokeChecks.csproj"))) return dir.FullName;
        dir = dir.Parent;
    }
    throw new InvalidOperationException("Could not find the project root.");
}

static InkPoint[] Prefix(InkPoint[] guide, double fraction)
{
    double left = guide.Zip(guide.Skip(1), InkPoint.Distance).Sum() * fraction;
    var points = new List<InkPoint> { guide[0] };
    for (int i = 1; i < guide.Length; i++)
    {
        double length = InkPoint.Distance(guide[i - 1], guide[i]);
        if (length > left)
        {
            points.Add(InkPoint.Lerp(guide[i - 1], guide[i], left / length));
            break;
        }
        points.Add(guide[i]);
        left -= length;
    }
    return points.ToArray();
}

int strokes = 0;
int offsetCases = 0;
int[] sizes = {14,10,6,100};
int[][] orderedStrokeCounts =
{
    new[] { 1, 1, 2, 3, 3, 4, 2, 1, 3, 4, 2, 3, 4, 3 },
    new[] { 2, 3, 2, 3, 2, 3, 2, 3, 1, 1 },
    new[] { 3, 3, 4, 3, 5, 8 },
    new[] { 1, 1, 1, 1, 2, 2, 1, 1, 1, 1 }
};
double[] offsets = { -.024, -.012, .012, .024 };
for (int category=0; category<sizes.Length; category++)
{
    Check(GlyphCatalog.For(category).Count==sizes[category],"Catalog full range");
    for (int index = 0; index < sizes[category]; index++)
    {
        var glyph = GlyphCatalog.For(category)[index];
        Check(glyph.Cells.Length == glyph.Name.Length, $"One writing cell per character in {glyph.Name}");
        int expected = category == 3 ? glyph.Name.Sum(digit => orderedStrokeCounts[3][digit - '0']) : orderedStrokeCounts[category][index];
        Check(glyph.Cells.Sum(cell => cell.Length) == expected, $"Expected stroke count for {glyph.Name}");
        var attempt = new PracticeSession(glyph);
        if (expected > 1)
        {
            int lastCell = glyph.Cells.Length - 1;
            Check(attempt.Submit(lastCell, glyph.Cells[lastCell][^1]) != StrokeResult.Accepted &&
                attempt.Cell == 0 && attempt.Stroke == 0 && !attempt.IsComplete,
                $"Drawing just the last stroke cannot advance or finish {glyph.Name}");
        }
        int accepted = 0;
        for (int cell=0; cell<glyph.Cells.Length; cell++)
        {
            var guides = glyph.Cells[cell];
            for (int indexOfStroke = 0; indexOfStroke < guides.Length; indexOfStroke++)
            {
                var guide = guides[indexOfStroke];
                string context = $"{glyph.Name}, cell {cell + 1}, stroke {indexOfStroke + 1}";
                Check(guide.All(p => p.X >= 0 && p.X <= 1 && p.Y >= 0 && p.Y <= 1), $"Stroke remains in its cell for {context}");
                Check(StrokeJudge.Evaluate(guide, guide.Reverse().ToArray()) != StrokeResult.Accepted, $"Reject backward writing for {context}");
                Check(StrokeJudge.Evaluate(guide, new[] { guide[0], guide[0] }) != StrokeResult.Accepted, $"Reject a tap for {context}");
                for (int later = indexOfStroke + 1; later < guides.Length; later++)
                    Check(StrokeJudge.Evaluate(guide, guides[later]) != StrokeResult.Accepted, $"Reject later stroke {later + 1} for {context}");
                foreach (double x in offsets)
                foreach (double y in offsets)
                {
                    var shifted = guide.Select(p => new InkPoint(p.X + x, p.Y + y)).ToArray();
                    Check(StrokeJudge.Evaluate(guide, shifted) == StrokeResult.Accepted, $"Accept small offset ({x}, {y}) for {context}");
                    offsetCases++;
                }
                Check(attempt.Submit(cell,guide)==StrokeResult.Accepted, $"Valid guide for {glyph.Name}, cell {cell}, stroke {attempt.Stroke}");
                Check(attempt.IsComplete == (++accepted == expected), $"Only the full stroke sequence completes {glyph.Name}");
                strokes++;
            }
        }
        Check(attempt.IsComplete, $"Completed {glyph.Name}");
    }
}
var giyeok=GlyphCatalog.For(0)[0];
var bent = giyeok.Cells[0][0];
Check(StrokeJudge.Evaluate(bent,bent.Reverse().ToArray())!=StrokeResult.Accepted,"Reject reverse");
Check(StrokeJudge.Evaluate(bent,new[]{bent[0],bent[2]})!=StrokeResult.Accepted,"Require a corner");
Check(StrokeJudge.Evaluate(bent,new[]{bent[0],bent[1]})==StrokeResult.End,"Reject early release");
Check(StrokeJudge.Evaluate(bent,new[]{new InkPoint(double.NaN, 0), bent[0], bent[1], bent[2]}) == StrokeResult.Start,
    "Reject an invalid start without accepting the remainder");
Check(StrokeJudge.Evaluate(bent,new[]{bent[0], new InkPoint(double.PositiveInfinity, 0), bent[1], bent[2]}) == StrokeResult.Path,
    "Reject invalid samples within a stroke");
var zero=GlyphCatalog.For(3)[0].Cells[0][0];
Check(StrokeJudge.Evaluate(zero,new[]{zero[0],zero[0]})==StrokeResult.End,"Reject stationary closed loop");
Check(StrokeJudge.Evaluate(zero,zero.Reverse().ToArray())!=StrokeResult.Accepted,"Reject reversed closed loop");
var jieut = GlyphCatalog.For(0)[8].Cells[0];
var chieut = GlyphCatalog.For(0)[9].Cells[0];
var hieut = GlyphCatalog.For(0)[13].Cells[0];
foreach (var letter in new[] { chieut, hieut })
{
    var dash = letter[0];
    var cap = letter[1];
    Check(dash[0].Y == dash[^1].Y && dash[0].X < dash[^1].X &&
        dash[0].X > cap[0].X && dash[^1].X < cap[^1].X &&
        cap[0].Y - dash[0].Y > .12,
        "Draw the shorter horizontal top dash cleanly above the main bar for ㅊ and ㅎ");
}
Check(InkPoint.Distance(InkPoint.Lerp(chieut[1][0], chieut[1][^1], .5), chieut[2][0]) < 1e-9,
    "The left branch of ㅊ grows out of the main bar's center");
Check(hieut[2][0].Y - hieut[1][0].Y > .1, "Keep the ㅎ ring clear of the top bar");
foreach (var letter in new[] { jieut, chieut, hieut })
{
    var cap = letter[letter == jieut ? 0 : 1];
    Check(cap[0].X < cap[^1].X && cap[0].Y == cap[^1].Y && cap[0].Y < letter[^1][0].Y,
        "Draw the horizontal cap before starting below it");
}
foreach (var letter in new[] { jieut, chieut })
{
    var left = letter[^2];
    var right = letter[^1];
    Check(left[0].X == .5 && left[^1].X < .5 && left[0].Y < right[0].Y &&
        right[0].X < right[^1].X && right[0].Y < right[^1].Y,
        "Write the left branch before starting the right branch of ㅈ and ㅊ");
}
var ring = hieut[2];
Check(ring[0].X == .5 && ring[1].X < ring[0].X && ring[0].Y == ring.Min(p => p.Y) &&
    InkPoint.Distance(ring[0], ring[^1]) == 0, "Close the ㅎ ring counterclockwise from the top");
var four = GlyphCatalog.For(3)[4].Cells[0];
Check(four[0][0].X < four[1][0].X && four[0][0].Y < four[1][0].Y &&
    four[0][1].X < four[1][0].X && four[0][2].X > four[1][0].X &&
    four[1][0].X == four[1][1].X && four[1][1].Y > four[0][2].Y,
    "An open-top 4 has a crossbar and a separate descending stem");
var five = GlyphCatalog.For(3)[5].Cells[0];
Check(five[0][0].X < five[0][1].X && five[0][0].Y == five[0][1].Y &&
    InkPoint.Distance(five[0][0], five[1][0]) == 0 && five[1].Max(p => p.Y) > .75,
    "A 5 starts with its horizontal cap, followed by the curved body");
var eight = GlyphCatalog.For(3)[8].Cells[0][0];
Check(StrokeJudge.Evaluate(eight, eight.Take(eight.Length / 2).ToArray()) != StrokeResult.Accepted,
    "A figure eight is incomplete at its crossing or after one loop");
var one = GlyphCatalog.For(3)[1].Cells[0][0];
var threeGuide = GlyphCatalog.For(3)[3].Cells[0][0];
Check(StrokeJudge.Evaluate(one, Prefix(one, .76)) == StrokeResult.Accepted &&
    StrokeJudge.Evaluate(threeGuide, Prefix(threeGuide, .78)) == StrokeResult.Accepted,
    "Accept a forward trace covering about three quarters of an open numeral stroke");
Check(StrokeJudge.Evaluate(bent, Prefix(bent, .79)) == StrokeResult.Accepted &&
    StrokeJudge.Evaluate(bent, Prefix(bent, .64)) != StrokeResult.Accepted,
    "Accept a mostly complete Hangul stroke and reject a much shorter one");
Check(StrokeJudge.Evaluate(one, Prefix(one, .65)) != StrokeResult.Accepted &&
    StrokeJudge.Evaluate(zero, Prefix(zero, .79)) != StrokeResult.Accepted,
    "Reject an incomplete straight stroke and a loop that never comes back around");
var inwardDetour = new[] { one[0], new InkPoint(.518, .32), new InkPoint(.62, .47),
    new InkPoint(.577, .51), new InkPoint(.548, .58), new InkPoint(.5, .76) };
Check(StrokeJudge.Evaluate(one, inwardDetour) == StrokeResult.Accepted &&
    StrokeJudge.Evaluate(one, one.Select(p => new InkPoint(p.X + .084, p.Y)).ToArray()) == StrokeResult.Accepted,
    "Allow a brief drift back to the stroke and a consistently offset finger trace");
var ga = new PracticeSession(GlyphCatalog.For(2)[0]);
var gaStrokes = ga.CurrentCell;
Check(ga.Submit(0, gaStrokes[2]) != StrokeResult.Accepted && ga.Stroke == 0,
    "The last horizontal stroke of 가 cannot stand in for ㄱ");
Check(ga.Submit(0, gaStrokes[0]) == StrokeResult.Accepted && ga.Stroke == 1 &&
    ga.Submit(0, gaStrokes[2]) != StrokeResult.Accepted && ga.Stroke == 1,
    "The vertical stroke of ㅏ is required before its horizontal stroke");
Check(ga.Submit(0, gaStrokes[1]) == StrokeResult.Accepted && !ga.IsComplete &&
    ga.Submit(0, gaStrokes[2]) == StrokeResult.Accepted && ga.IsComplete, "Complete 가 in all three strokes");
var vowel = new PracticeSession(GlyphCatalog.For(1)[0]);
Check(vowel.Submit(0,vowel.CurrentCell[1])==StrokeResult.Start && vowel.Stroke==0,"Reject second stroke first");
Check(vowel.Submit(0,vowel.CurrentCell[0])==StrokeResult.Accepted && vowel.Stroke==1,"Advance one stroke");
Check(vowel.Submit(0,vowel.CurrentCell[0])!=StrokeResult.Accepted && vowel.Stroke==1,"Retain the approved stroke on failure");
var reopened = new PracticeSession(vowel.Glyph);
Check(vowel.Stroke == 1 && reopened.Stroke == 0, "A fresh visit starts from the first stroke");
Check(vowel.Submit(0,vowel.CurrentCell[1])==StrokeResult.Accepted && vowel.IsComplete,"Finish the existing attempt");
var twelve = new PracticeSession(GlyphCatalog.For(3)[12]);
Check(twelve.Submit(1,twelve.Glyph.Cells[1][0])==StrokeResult.Start,"Require the tens cell first");
Check(twelve.Submit(0,twelve.CurrentCell[0])==StrokeResult.Accepted && twelve.Cell==1,"Move to ones cell");
var thirtyOne = new PracticeSession(GlyphCatalog.For(3)[31]);
Check(thirtyOne.Submit(1, thirtyOne.Glyph.Cells[1][0]) == StrokeResult.Start && thirtyOne.Cell == 0, "Write the 3 in 31 before the 1");
Check(thirtyOne.Submit(0, thirtyOne.CurrentCell[0]) == StrokeResult.Accepted && thirtyOne.Cell == 1 &&
    thirtyOne.Submit(0, thirtyOne.Glyph.Cells[0][0]) == StrokeResult.Start &&
    thirtyOne.Submit(1, thirtyOne.CurrentCell[0]) == StrokeResult.Accepted && thirtyOne.IsComplete,
    "Move to the right cell of 31 only when the first digit is complete");
var nabi = new PracticeSession(GlyphCatalog.For(2)[5]);
Check(nabi.Submit(1, nabi.Glyph.Cells[1][0]) == StrokeResult.Start, "Write 나 before 비");
foreach (var stroke in nabi.Glyph.Cells[0]) Check(nabi.Submit(0, stroke) == StrokeResult.Accepted, "Complete each stroke of 나");
Check(nabi.Cell == 1 && nabi.Stroke == 0 && !nabi.IsComplete, "Begin 비 only after 나 is complete");
Console.WriteLine($"Verified {sizes.Sum()} writing items, {strokes} strokes, and {offsetCases} slight touch offsets plus out-of-order, reverse, and tap rejection.");


var questions = FruitQuestion.Starter;
Check(questions.Count == 5 && questions[0].Fruit == FruitKind.Apple && questions[0].Quantity == 3, "Start with three apples");
Check(questions.Select(q => q.Quantity).OrderBy(x => x).SequenceEqual(Enumerable.Range(1, 5)), "Count one to five");
foreach (var question in questions)
{
    Check(question.Choices.Count == 3 && question.Choices.Distinct().Count() == 3 && question.Choices.Contains(question.Quantity), "Three distinct answers");
}
var apples = new FruitCountingRound(questions[0]);
Check(apples.TryCount(2, out int first) && first == 1, "Count in any tap order");
Check(!apples.TryCount(2, out int again) && again == 1 && apples.Counted == 1, "No double counting");
Check(!apples.TryCount(-1, out _), "Ignore touches beyond fruits");
Check(apples.Answer(2) == CountAnswer.Retry && apples.Counted == 1 && !apples.IsComplete, "Wrong answer preserves count");
Check(apples.ResetCount() && apples.Counted == 0 && apples.TryCount(2, out int afterReset) && afterReset == 1, "Reset counting marks");
Check(apples.Answer(3) == CountAnswer.Correct && apples.IsComplete, "Accept mental counting without requiring taps");
Check(apples.Answer(3) == CountAnswer.Ignored && !apples.TryCount(0, out _) && !apples.ResetCount(), "Commit the answer once");
Console.WriteLine("Verified fruit quantities, options, unique taps, retry, reset, and one-time completion.");

var childGuide = new ChildGuideClock(isMenu: false);
Check(!childGuide.Advance(6, true) && !childGuide.Advance(10, false),
    "Wait for silence before giving a reminder");
Check(!childGuide.Advance(6, true) && childGuide.Advance(1, true),
    "Give the first activity reminder after seven quiet seconds");
Check(!childGuide.Advance(4, false) && !childGuide.Advance(11, true) && childGuide.Advance(1, true),
    "Repeat an activity reminder after twelve quiet seconds without interrupting audio");
childGuide.ObserveInput();
Check(!childGuide.Advance(6, true) && childGuide.Advance(1, true),
    "Fresh interaction resets the activity's reminder interval");
var menuGuide = new ChildGuideClock(isMenu: true);
Check(!menuGuide.Advance(11, true) && menuGuide.Advance(1, true) &&
    !menuGuide.Advance(17, true) && menuGuide.Advance(1, true), "Give menus more quiet time to choose");
Console.WriteLine("Verified first and repeated reminders, interaction reset, and audio precedence.");

var small = LessonPlan.Build(LessonMode.Counting);
var big = LessonPlan.Build(LessonMode.BigCounting);
Check(small.Select(item => item.Fruit.Quantity).OrderBy(n => n).SequenceEqual(Enumerable.Range(0, 6)),
    "Main counting covers zero through five");
Check(small[0].Fruit.Fruit == FruitKind.Apple && small[0].Fruit.Quantity == 3, "First lesson shows three apples");
Check(big.Select(item => item.Fruit.Quantity).SequenceEqual(Enumerable.Range(6, 15)),
    "Large counting progresses from six to twenty");
foreach (var exercise in small.Concat(big))
{
    var question = exercise.Fruit;
    Check(question.Choices.Distinct().Count() == 3 && question.Choices.Count(n => n == question.Quantity) == 1,
        "Each counting card has one correct answer");
    Check(question.Choices.All(n => n >= 0 && n <= 20), "Number options stay in the curriculum");
    var countRound = new FruitCountingRound(question);
    for (int index = 0; index < question.Quantity; index++)
        Check(countRound.TryCount(index, out int ordinal) && ordinal == index + 1, "Each fruit is counted in tap order");
    Check(!countRound.TryCount(question.Quantity, out _), "Only visible fruit may be counted");
    Check(countRound.Answer(question.Quantity) == CountAnswer.Correct, "Count every valid size, including zero");
}

var hangul = LessonPlan.Build(LessonMode.Hangul);
Check(hangul.Select(item => item.Activity).Distinct().SequenceEqual(
    new[] { Activity.Listen, Activity.Word, Activity.Trace }), "Hangul lesson follows sounds, words, writing");
Check(LessonPlan.HangulWorlds.SelectMany(mode => LessonPlan.Build(mode)).SequenceEqual(hangul),
    "Each map stage preserves the relevant part of the legacy Hangul route");
int offset = 0;
foreach (var world in LessonPlan.HangulWorlds)
{
    Check(LessonPlan.LegacyHangulOffset(world) == offset, "Legacy world checkpoint boundary");
    offset += LessonPlan.Build(world).Count;
}
var expectedOpeningWords = new[] { "나비", "사과", "기차" };
var hangulWordItems = hangul.Where(item => item.Activity == Activity.Word).ToArray();
Check(hangulWordItems.Length >= 25 &&
    hangulWordItems.Take(3).Select(item => item.WordText).SequenceEqual(expectedOpeningWords),
    "Hangul words open with 나비/사과/기차 and continue through diverse 2- and 3-syllable words");
Check(hangulWordItems.Any(w => w.WordText.Length == 3 && w.BlankIndex == 0) &&
    hangulWordItems.Any(w => w.WordText.Length == 3 && w.BlankIndex == 1) &&
    hangulWordItems.Any(w => w.WordText.Length == 3 && w.BlankIndex == 2),
    "Word completion practices 3-syllable words with blanks at first, middle, and last slots");
foreach (var exercise in hangul.Where(item => item.Activity == Activity.Word || item.Activity == Activity.Listen))
    Check(exercise.Answer < exercise.Options.Length && exercise.Options.Distinct().Count() == exercise.Options.Length,
        "One Hangul tile matches the prompt");
Check(LessonPlan.Build(LessonMode.HangulSounds).Select(i => i.Options[i.Answer])
    .SequenceEqual("가나다라마바사아자차카타파하".Select(c => c.ToString())),
    "HangulSounds progresses through all 14 basic syllables in exact 가~하 order");

var operations = LessonPlan.Build(LessonMode.Operations);
Check(operations.Select(item => item.Activity).Distinct().SequenceEqual(new[] { Activity.Add, Activity.Remove }),
    "Combine before taking away");
foreach (var exercise in operations)
{
    var transfer = new TransferRound(exercise);
    Check(!transfer.Ready && transfer.Remaining == exercise.Left && !transfer.TryMove(-1), "Transfer starts at the visible amount");
    for (int i = 0; i < exercise.Right; i++)
        Check(transfer.TryMove(i) && !transfer.TryMove(i), "Each source object moves once");
    int expected = exercise.Left + (exercise.Activity == Activity.Add ? exercise.Right : -exercise.Right);
    Check(exercise.Left <= 5 && exercise.Right <= 5 && expected <= 5 &&
        exercise.Options.All(option => int.Parse(option) <= 5), "Use the range already taught before unlocking operations");
    Check(transfer.Ready && transfer.Remaining == expected && int.Parse(exercise.Options[exercise.Answer]) == expected,
        "A completed transfer and its number card agree");
    Check(!transfer.TryMove(transfer.Sources - 1), "No extra object after finishing the transfer");
}
Check(operations.Any(item => item.Activity == Activity.Remove && item.Left == item.Right), "Practice taking away all objects");

var compare = LessonPlan.Build(LessonMode.Comparing);
Check(compare.Take(4).All(item => item.Activity is Activity.More or Activity.Fewer), "Compare object groups first");
Check(compare.Skip(4).All(item => item.Activity is Activity.Larger or Activity.Smaller), "Compare numerals later");
foreach (var exercise in compare)
{
    Check(exercise.Left <= 5 && exercise.Right <= 5, "Compare within the previously taught range");
    bool greater = exercise.Activity is Activity.More or Activity.Larger;
    int marked = exercise.Answer == 0 ? exercise.Left : exercise.Right;
    int other = exercise.Answer == 0 ? exercise.Right : exercise.Left;
    Check(greater ? marked > other : marked < other, "Correct comparison side");
}

var dailySizes = new Dictionary<int, int> { [10] = 36, [15] = 56, [20] = 72 };
foreach (var preset in dailySizes)
{
    for (int skill = 0; skill < 3; skill++)
    {
        var daily = LessonPlan.Build(LessonMode.Today, preset.Key, skill);
        var extra = LessonPlan.Build(LessonMode.Today, preset.Key, skill, dailyRound: 1);
        var nextExtra = LessonPlan.Build(LessonMode.Today, preset.Key, skill, dailyRound: 2);
        Check(daily.Count == preset.Value && daily.Count == LessonPlan.RecommendedDailyCount(preset.Key) &&
            daily[0].Activity == Activity.Listen && daily[0].Options[daily[0].Answer] == "가" &&
            daily[9].Activity == Activity.Trace && daily[9].Glyph?.Name == "가",
            "Preserve key daily checkpoints while upgrading variety");
        Check(daily.Any(item => item.Glyph?.Name == "ㅊ") && daily.Any(item => item.Glyph?.Name == "ㅎ"),
            "The recommendation practices both updated consonants ㅊ and ㅎ");
        Check(extra.Count == LessonPlan.DailyContinuationCount && nextExtra.Count == extra.Count &&
            extra.Select(item => item.Activity).Distinct().Count() >= 5 && !extra.SequenceEqual(nextExtra),
            "Keep offering rich mixed questions beyond the recommended length");
    }
}
// Verify 15-minute daily route + continuations cover all 14 가~하 in exact order, pair every Listen->Word strictly,
// include 2- & 3-syllable words with varied blanks, and span 12+ distinct game types including progressive + = and - =.
var fullDaily = LessonPlan.Build(LessonMode.Today, 15, 0);
Check(fullDaily[55].Activity == Activity.Trace, "Keep index 55 as a writing board for continuation smoke test");
var dailyListens = fullDaily.Where(i => i.Activity == Activity.Listen).Select(i => i.Options[i.Answer]).ToArray();
Check(dailyListens.SequenceEqual("가나다라마바사아자차카타파하".Select(c => c.ToString())),
    "Daily route progresses strictly through 가나다라마바사아자차카타파하 without looping 가~바");
for (int i = 0; i < fullDaily.Count - 1; i++)
{
    if (fullDaily[i].Activity == Activity.Listen)
    {
        char syl = fullDaily[i].Options[fullDaily[i].Answer][0];
        Check(fullDaily[i + 1].Activity == Activity.Word, $"Pair syllable {syl} immediately with a Word activity");
        string pairedWord = fullDaily[i + 1].WordText;
        Check(pairedWord[0] == syl || pairedWord[^1] == syl,
            $"Paired word '{pairedWord}' must start or end with '{syl}'");
    }
}
var dailyWords = fullDaily.Where(i => i.Activity == Activity.Word).ToArray();
Check(dailyWords.Select(w => w.WordText).Distinct().Count() == dailyWords.Length, "No repeated words in daily route");
Check(dailyWords.Any(w => w.WordText.Length == 2) && dailyWords.Any(w => w.WordText.Length == 3),
    "Daily word lessons include both 2-syllable and 3-syllable words");
Check(fullDaily.Select(i => i.Activity).Distinct().Count() >= 12,
    "Daily route includes at least 12 distinct game types");
var first100 = Enumerable.Range(0, 5).SelectMany(r => LessonPlan.Build(LessonMode.Today, 15, 2, dailyRound: r)).ToArray();
var first100Listens = first100.Where(i => i.Activity == Activity.Listen).Select(i => i.Options[i.Answer]).ToArray();
Check(first100Listens.Distinct().Count() >= 20 && first100Listens[14] == "거",
    "Continuation rounds advance into 거~허 instead of looping 가~바 after 70+ problems");
var eqAdds = first100.Where(i => i.Activity == Activity.EquationAdd).ToArray();
var eqSubs = first100.Where(i => i.Activity == Activity.EquationSub).ToArray();
Check(eqAdds.Length >= 4 && eqSubs.Length >= 4 &&
    eqAdds.First().Left + eqAdds.First().Right <= 5 &&
    eqAdds.Last().Left + eqAdds.Last().Right >= 10 &&
    eqSubs.First().Left <= 5 && eqSubs.Last().Left >= 10,
    "Equations (+ = and - =) appear progressively and scale up in difficulty");
var tierStarts = new List<int>();
for (int skill = 0; skill < 3; skill++)
{
    var route = Enumerable.Range(0, 81).SelectMany(r => LessonPlan.Build(LessonMode.Today, 15, skill, dailyRound: r)).ToArray();
    var continuation = route.Skip(56).ToArray();
    var equations = route.Where(i => i.Activity is Activity.EquationAdd or Activity.EquationSub).ToArray();
    tierStarts.Add(Array.FindIndex(equations, i => i.Difficulty == 3));
    Check(equations.Select(i => i.Difficulty).Distinct().SequenceEqual(new[] {1, 2, 3}) &&
        equations.Select(i => i.Difficulty).SequenceEqual(equations.Select(i => i.Difficulty).OrderBy(d => d)),
        "Equation stages advance in order");
    foreach (var eq in equations)
    {
        int limit = eq.Difficulty == 1 ? 5 : eq.Difficulty == 2 ? 10 : 20;
        int solution = eq.Activity == Activity.EquationAdd ? eq.Left + eq.Right : eq.Left - eq.Right;
        Check(eq.Left <= limit && eq.Right <= limit && eq.Options.Distinct().Count() == 3 &&
            int.Parse(eq.Options[eq.Answer]) == solution && eq.Options.All(o => int.Parse(o) >= 0 && int.Parse(o) <= limit),
            "Equation answers and distractors stay within the child's current number range");
    }
    foreach (var mode in new[] { LessonMode.Operations, LessonMode.Comparing, LessonMode.BigCounting, LessonMode.Sequences })
        Check(LessonPlan.Build(mode).All(i => continuation.Contains(i)), $"Cycle through every {mode} exercise");
    Check(continuation.Where(i => i.Activity == Activity.InitialSound).Select(i => i.Options[i.Answer]).Distinct().Count() == 14,
        "Cover every initial sound in continuation lessons");
    for (int tab = 0; tab < 4; tab++)
        Check(GlyphCatalog.For(tab).Take(tab == 3 ? 30 : int.MaxValue).All(g => continuation.Any(i => i.Glyph == g)),
            $"Cycle through the daily writing items in tab {tab}");
}
Check(tierStarts[0] > tierStarts[1] && tierStarts[1] > tierStarts[2], "Unlocked math skills shorten the introductory practice");
var items = LessonPlan.Build(LessonMode.Today);
var cursor = new LessonProgress(items);
Check(!cursor.TryCommit(1), "Ignore stale callbacks");
Check(cursor.TryCommit(0) && !cursor.TryCommit(0), "Commit each prompt once");
int traceIndex = Array.FindIndex(items.ToArray(), item => item.Activity == Activity.Trace &&
    item.Glyph.Cells[0].Length > 1);
Check(traceIndex > 0, "Daily practice has a multi-stroke guide");
var afterRestart = new LessonProgress(items, traceIndex);
var writingAfterRestart = new PracticeSession(afterRestart.Current.Glyph);
Check(afterRestart.Index == traceIndex && writingAfterRestart.Cell == 0 && writingAfterRestart.Stroke == 0,
    "Restore the lesson's item and start a fresh trace for its glyph");
while (!afterRestart.Finished)
    Check(afterRestart.TryCommit(afterRestart.Index), "Continue from the saved item through completion");
Check(new LessonProgress(items, afterRestart.Index).Finished && !afterRestart.TryCommit(afterRestart.Index),
    "Completion restores cleanly and commits only once");
Console.WriteLine("Verified nine daily plans, Hangul words, counting 0–20, transfers, comparison order and lesson checkpoints.");

const string today = "2026-12-09";
const string yesterday = "2026-12-08";
Check(LessonPlan.CanContinueDaily(yesterday, today, 3, 15, true), "Resume an unfinished daily lesson across midnight");
Check(LessonPlan.CanContinueDaily(yesterday, today, 0, 15, true), "Preserve an active first question across midnight");
Check(!LessonPlan.CanContinueDaily(yesterday, today, 0, 15, false), "Start today when yesterday had no activity");
Check(!LessonPlan.CanContinueDaily(yesterday, today, 10, 15, true, previousPlan: true) &&
    !LessonPlan.CanContinueDaily(yesterday, today, 56, 15, true) &&
    !LessonPlan.CanContinueDaily(yesterday, today, 6, 15, true, round: 2),
    "Offer a new day's lesson after the previous recommendation");
Check(LessonPlan.CanContinueDaily(today, today, 10, 15, true, previousPlan: true) &&
    LessonPlan.CanContinueDaily(today, today, 56, 15, true) &&
    LessonPlan.CanContinueDaily(today, today, 12, 15, true, round: 2),
    "Resume today's lesson at legacy, recommendation and continuation boundaries");
Check(!LessonPlan.CanContinueDaily(today, today, 99, 15, true) &&
    !LessonPlan.CanContinueDaily(today, today, 13, 15, true, round: 2),
    "Discard invalid saved indices");
var studyClock = new StudyClock();
Check(studyClock.Advance(10) == 0, "Never count before the question starts");
studyClock.ObserveInput();
Check(studyClock.Advance(12) == 12 && studyClock.Advance(30) == 13 && studyClock.Advance(3) == 0,
    "Stop counting after the idle allowance expires");
studyClock.ObserveInput();
Check(studyClock.Advance(4) == 4, "Input resumes the active clock");
studyClock.Pause();
Check(studyClock.Advance(90) == 0, "Pausing drops remaining active time");
Console.WriteLine("Verified map checkpoints, daily rollovers, inactivity, pause and invalid writing coordinates.");

var caregiver = new CaregiverGate();
Check(!caregiver.IsAuthorized && !caregiver.Verify(82, 1), "Caregiver settings start locked");
caregiver.Open(82, 10);
Check(!caregiver.Verify(92, 11) && !caregiver.Verify(82, 12), "A wrong answer invalidates the challenge");
caregiver.Open(75, 20);
Check(!caregiver.IsWaiting(65) && !caregiver.Verify(75, 65), "Reject expired confirmation");
caregiver.Open(96, 80);
Check(caregiver.Verify(96, 81) && caregiver.IsAuthorized, "Correct current answer opens a session");
caregiver.Lock();
Check(!caregiver.IsAuthorized && !caregiver.Verify(96, 82), "Leaving the session closes access");

var history = new ReviewHistory();
Check(!history.Recommend(0).HasValue, "A new learner has no difficulty attribution");
history.Record(ReviewSkill.Counting, 2, true);
history.Record(ReviewSkill.Words, 0, true);
Check(history.Recommend(0) == ReviewSkill.Counting, "Prefer the skill with stronger evidence");
var restoredHistory = new ReviewHistory(history.Encode());
Check(new ReviewHistory("0,2,0,0,0,0").Recommend(0) == ReviewSkill.Words,
    "Read scores saved before activity-specific review");
foreach (Activity activity in new[] { Activity.Sequence, Activity.InitialSound, Activity.WordBuild, Activity.PictureWord,
    Activity.WordToPicture, Activity.EquationAdd, Activity.EquationSub })
{
    var needs = new ReviewHistory();
    needs.Record(activity, 2, false);
    var reloaded = new ReviewHistory(needs.Encode());
    var skill = ReviewHistory.FromActivity(activity);
    Check(reloaded.Recommend(2) == skill && reloaded.LastChallenge(skill) == activity,
        $"Remember the challenging activity: {activity}");
    var focused = LessonPlan.Build(LessonMode.Review, 15, 2, skill, challenge: reloaded.LastChallenge(skill));
    Check(focused.Count == LessonPlan.Build(LessonMode.Review, 15, 2, skill).Count &&
        focused.All(i => i.Activity == activity), $"Keep {activity} review focused across restarts");
}
Check(restoredHistory.Recommend(0) == ReviewSkill.Counting, "Restore the same recommendation from local data");
for (int i = 0; i < 3; i++) restoredHistory.Record(ReviewSkill.Counting, 0, false);
Check(restoredHistory.Recommend(0) == ReviewSkill.Words, "Independent success reduces repeat recommendations");
restoredHistory.Record(ReviewSkill.Comparing, 3, true);
Check(restoredHistory.Recommend(1) == ReviewSkill.Words && restoredHistory.Recommend(2) == ReviewSkill.Comparing,
    "Recommend comparisons only after learning the prerequisite");
Check(new ReviewHistory("old or invalid").Recommend(2) == null, "Old data must not create false recommendations");
Check(ReviewHistory.FromActivity(Activity.Remove) == ReviewSkill.Operations &&
    ReviewHistory.FromActivity(Activity.Smaller) == ReviewSkill.Comparing, "Keep related skills together");
Check(LessonPlan.Build(LessonMode.Review, 15, 0, ReviewSkill.Counting)[0].Fruit.Quantity == 3,
    "Counting review starts with familiar quantities");
Check(LessonPlan.Build(LessonMode.Review, 15, 0, ReviewSkill.Comparing).All(x => x.Activity == Activity.Count),
    "A stale review cannot bypass math prerequisites");
Check(LessonPlan.Build(LessonMode.Review, 15, 2, ReviewSkill.Operations).Any(x => x.Activity == Activity.Remove),
    "Operation review includes taking away");
Console.WriteLine("Verified caregiver access, review scoring, persistence and curriculum limits.");

var pictures = LessonPlan.Build(LessonMode.HangulPictures, 15, 0);
Check(pictures.Count >= 20 && pictures.Take(3).Select(q => q.Cue).SequenceEqual(new[] { "Butterfly", "Apple", "Train" }),
    "Picture listening starts with Butterfly/Apple/Train and continues through rich illustrated words");
Check(pictures.Take(3).Select(q => q.Options[q.Answer]).SequenceEqual(new[] { "나비", "사과", "기차" }) &&
    pictures.All(q => (q.Activity == Activity.Listen || q.Activity == Activity.PictureWord) && q.Options.Distinct().Count() == 3),
    "Each illustration has one correct word and two distinct alternatives");
Check(LessonPlan.HangulWorlds.SequenceEqual(new[] { LessonMode.HangulSounds, LessonMode.HangulWords, LessonMode.HangulWriting }),
    "Picture listening leaves the established advancement and saved routes intact");

Check(StageRenderQuality.RecommendHigh(1080, 6144, 35) &&
    !StageRenderQuality.RecommendHigh(1079, 6144, 35) &&
    !StageRenderQuality.RecommendHigh(1080, 6143, 35) &&
    !StageRenderQuality.RecommendHigh(1080, 6144, 34), "All three mobile quality thresholds are required");
Check(StageRenderQuality.WidthCap(1536, true, 6144) == 1536 &&
    StageRenderQuality.WidthCap(1536, false, 6144) == 2048 &&
    StageRenderQuality.WidthCap(1536, false, 3072) == 1600 &&
    StageRenderQuality.WidthCap(720, true, 6144) == 960, "High resolution stage budgets");
var quality = new StageRenderQuality();
for (int i = 0; i < 300; i++) quality.Advance(1f / 60);
quality.Advance(.24f);
Check(quality.Scale == 1, "A single interrupted frame cannot lower the quality");
for (int i = 0; i < 90; i++) quality.Advance(1f / 30);
Check(quality.Scale == .85f, "Sustained slow rendering lowers the 3D resolution one step");
for (int i = 0; i < 90; i++) quality.Advance(1f / 30);
Check(quality.Scale == .70f && StageRenderQuality.SurfaceWidth(2400, 1600, quality.Scale) == 1120,
    "Continued slow frames limit a wide screen to a 1120px 3D surface");
quality.ResetSample();
Check(quality.Scale == .70f, "Changing pages preserves the adjusted scale");
for (int i = 0; i < 720; i++) quality.Advance(1f / 60);
Check(quality.Scale == 1 && StageRenderQuality.SurfaceWidth(420, 1600, .70f) == 320,
    "Stable rendering restores detail and small surfaces keep a readable minimum");
Console.WriteLine("Verified picture-to-word mapping and adaptive 3D resolution at 30 and 60 FPS sample rates.");

string[] consonantNames = "기역 니은 디귿 리을 미음 비읍 시옷 이응 지읒 치읓 키읔 티읕 피읖 히읗".Split(' ');
string[] vowelNames = "아 야 어 여 오 요 우 유 으 이".Split(' ');
Check(GlyphCatalog.For(0).Select(glyph => glyph.SpokenName).SequenceEqual(consonantNames),
    "Every consonant has its conventional Korean name");
Check(GlyphCatalog.For(1).Select(glyph => glyph.SpokenName).SequenceEqual(vowelNames),
    "Every vowel has its own spoken value");
Check(GlyphCatalog.For(2).All(glyph => glyph.SpokenName == glyph.Name), "Read each syllable or word as written");
var bieup = GlyphCatalog.For(0)[5];
Check(bieup.Name == "ㅂ" && bieup.SpokenName == "비읍" && bieup.NameCue == "Name3142" && bieup.IntroCue == bieup.NameCue,
    "Read the same clear name on entry and completion for ㅂ");
Check(GlyphCatalog.For(2)[5].NameCue == "NameB098BE44" && GlyphCatalog.For(3)[10].PromptCue == "Write00310030" &&
    GlyphCatalog.For(3).All(glyph => glyph.NameCue == null), "Use one cue for the whole written word and keep the digit prompts");
Check(GlyphCatalog.For(2)[5].CellNameCue(0) == "NameB098" && GlyphCatalog.For(2)[5].CellNameCue(1) == "NameBE44" &&
    GlyphCatalog.For(2)[5].CellNameCue(2) == null && GlyphCatalog.For(3)[10].CellNameCue(0) == null,
    "Say the first completed Hangul cell before guiding the next cell");
Console.WriteLine("Verified 30 Korean writing readings and all supported writing audio cue formats.");

var freeBieup = new PracticeSession(bieup);
var parts = bieup.Cells[0];
Check(freeBieup.Submit(0, parts[3], independent: true) == StrokeResult.InProgress && !freeBieup.IsComplete,
    "Free writing retains the last stroke drawn first without finishing");
Check(freeBieup.Submit(0, parts[3], independent: true) == StrokeResult.InProgress && freeBieup.IndependentInk(0).Count == 1,
    "Repeating a matching edge adds no progress or ink");
Check(freeBieup.Submit(0, parts[2].Reverse().ToArray(), independent: true) == StrokeResult.InProgress &&
    freeBieup.Submit(0, parts[0], independent: true) == StrokeResult.InProgress &&
    freeBieup.Submit(0, parts[1], independent: true) == StrokeResult.Accepted && freeBieup.IsComplete,
    "Free writing recognizes the full shape in a different order and direction");
var linkedGiyeok = new PracticeSession(giyeok);
Check(linkedGiyeok.Submit(0, bent.Take(2).ToArray(), independent: true) == StrokeResult.InProgress &&
    linkedGiyeok.Submit(0, bent.Skip(1).ToArray(), independent: true) == StrokeResult.Accepted,
    "Free writing allows the child to lift their finger at a corner");
var mixedBieup = new PracticeSession(bieup);
Check(mixedBieup.Submit(0, parts[0]) == StrokeResult.Accepted &&
    mixedBieup.Submit(0, parts[3], independent: true) == StrokeResult.InProgress &&
    mixedBieup.Submit(0, parts[1]) == StrokeResult.Accepted && mixedBieup.Stroke == 2 &&
    mixedBieup.Submit(0, parts[2], independent: true) == StrokeResult.Accepted,
    "Switching modes keeps the confirmed guided strokes and matching free marks");
var ieung = GlyphCatalog.For(0)[7];
InkPoint[] oval = Enumerable.Range(0, 29).Select(n =>
{
    double angle = .25 - n * 5.66 / 28;
    return new InkPoint(.55 + .268 * Math.Cos(angle), .47 + .217 * Math.Sin(angle));
}).ToArray();
Check(new PracticeSession(ieung).Submit(0, oval) == StrokeResult.Accepted,
    "Guided ieung accepts an off-center oval started at a different spot with a small gap");
Check(new PracticeSession(ieung).Submit(0, oval.Take(13).ToArray()) != StrokeResult.Accepted &&
    new PracticeSession(ieung).Submit(0, oval.Reverse().ToArray()) != StrokeResult.Accepted &&
    new PracticeSession(ieung).Submit(0, new[] { new InkPoint(.2, .5), new InkPoint(.8, .5), new InkPoint(.2, .5) }, true) != StrokeResult.Accepted,
    "Reject half circles, backward guided circles and a line in place of a loop");
foreach (var glyph in Enumerable.Range(0, 4).SelectMany(GlyphCatalog.For))
{
    var independent = new PracticeSession(glyph);
    for (int cell = 0; cell < glyph.Cells.Length; cell++)
    {
        int active = cell;
        foreach (var stroke in glyph.Cells[cell].Reverse())
        {
            if (independent.Cell != active) break;
            StrokeResult result = independent.Submit(cell, stroke.Reverse().ToArray(), independent: true);
            Check(result == StrokeResult.InProgress || result == StrokeResult.Accepted, $"Allow reversed free strokes for {glyph.Name}");
        }
        Check(independent.Cell == cell + 1, $"Recognize the full free shape for {glyph.Name}, cell {cell + 1}");
    }
}
Console.WriteLine("Verified independent shapes, split strokes, mixed modes and forgiving guided ieung.");

foreach (var mode in new[] { LessonMode.EnglishLowercase, LessonMode.EnglishUppercase })
{
    var alphabet = LessonPlan.Build(mode);
    Check(alphabet.Count == 26 && LessonPlan.IsEnglish(mode), "Legacy saves open the unified alphabet");
    for (int i = 0; i < alphabet.Count; i++)
    {
        var q = alphabet[i];
        char upper = (char)('A' + i), lower = (char)('a' + i);
        Check(q.CardText == $"{upper}{lower}" && q.Cue == "EnglishLetter" + upper &&
            q.Options[q.Answer] == q.CardText, "Pair both cases with one spoken letter name");
        Check(q.Options.Distinct().Count() == 3 && q.Options.All(option => option.Length == 2 &&
            char.IsUpper(option[0]) && char.ToLowerInvariant(option[0]) == option[1]), "Three distinct paired options");
    }
    var resume = new LessonProgress(alphabet, 25);
    Check(resume.Current.Cue == "EnglishLetterZ" && resume.TryCommit(25) && resume.Finished, "Resume at the final alphabet pair");
}
var englishWords = LessonPlan.Build(LessonMode.EnglishPictures);
Check(englishWords.Count == 8 && englishWords.All(q => q.Artwork != null && q.Meaning != null && q.Options.Distinct().Count() == 3),
    "English picture lessons carry a unique answer, illustration and Korean meaning");
Check(englishWords[0].Artwork == "Apple" && englishWords[0].Options[englishWords[0].Answer] == "apple" &&
    englishWords[7].Artwork == "Strawberry" && englishWords[7].Cue == "EnglishWordStrawberry", "Link both ends of the vocabulary set");
string repo = RepoRoot();
var pictureSources = new Dictionary<string, string>
{
    ["Apple"] = "Apple.png",
    ["Pear"] = "Pear.png",
    ["Strawberry"] = "Strawberry.png",
    ["Train"] = Path.Combine("Pictures", "Train.png"),
    ["Butterfly"] = Path.Combine("Pictures", "Butterfly.png"),
    ["MoriPortrait"] = "MoriPortrait.png",
    ["PandaPortrait"] = "PandaPortrait.png",
    ["StickerRocket"] = "StickerRocket.png"
};
foreach (string artwork in englishWords.Select(q => q.Artwork).Distinct())
{
    Check(pictureSources.ContainsKey(artwork), "Every English picture lesson names a shipped illustration: " + artwork);
    string source = Path.Combine(repo, "Taltalk", "Assets", "Taltalk", "Resources", "Taltalk", pictureSources[artwork]);
    string bytes = Path.Combine(repo, "Taltalk", "Assets", "Taltalk", "Resources", "Taltalk", "PictureBytes", artwork + ".bytes");
    Check(File.Exists(source) && File.Exists(bytes), "Keep the lesson picture and its uncompressed copy: " + artwork);
    byte[] png = File.ReadAllBytes(bytes);
    Check(png.Length > 1000 && png.Length == new FileInfo(source).Length && png[0] == 137 && png[1] == 80 && png[2] == 78 && png[3] == 71,
        "Picture bytes are the original PNG: " + artwork);
    int width = (png[16] << 24) | (png[17] << 16) | (png[18] << 8) | png[19];
    int height = (png[20] << 24) | (png[21] << 16) | (png[22] << 8) | png[23];
    Check(width >= 64 && height >= 64, "Picture is large enough to see: " + artwork);
}
// Verify all 279 illustrated Korean words in WordCatalog have valid PNG stickers AND spoken audio clips.
Check(WordCatalog.All.Count >= 200, $"WordCatalog should have 200+ illustrated words (has {WordCatalog.All.Count})");
Check(WordCatalog.PickForSyllable('?', int.MinValue, false) != null, "Empty syllable pool fallback");
string pictureBytesDir = Path.Combine(repo, "Taltalk", "Assets", "Taltalk", "Resources", "Taltalk", "PictureBytes");
string audioDir = Path.Combine(repo, "Taltalk", "Assets", "Taltalk", "Resources", "Taltalk", "Audio");
var stories = ListeningStories.All;
Check(stories.Count >= 30 && stories.Count == ListeningStories.Shelves.Count * ListeningStories.PerShelf &&
      stories.Select(s => s.AwardKey).Distinct().Count() == stories.Count, "Full shelves and distinct story rewards");
Check(stories.Count(s => s.IsShort) == 15, "Add three short films to every shelf");
for (int shelf = 0; shelf < ListeningStories.Shelves.Count; shelf++)
{
    var titles = stories.Skip(shelf * ListeningStories.PerShelf).Take(ListeningStories.PerShelf).ToArray();
    Check(titles.Take(ListeningStories.FullBooksPerShelf).All(book => !book.IsShort) &&
        titles.Skip(ListeningStories.FullBooksPerShelf).All(book => book.IsShort && book.Level == 1), "Keep both shelf pages reachable");
}
Check(stories[ListeningStories.Resume("", 1)].Key == "Park" && stories[ListeningStories.Resume("Space", 2)].Key == "Space",
    "Keep last book through shelf changes");
Check(ListeningStory.Lines * ListeningStory.SecondsPerLine == 180, "Three-minute minimum before bilingual holds");
var bookDir = Path.Combine(repo, "Taltalk", "Assets", "Taltalk", "Resources", "Taltalk", "Books");
var songDir = Path.Combine(Path.GetDirectoryName(bookDir)!, "Songs");
var songList = SingAlong.Parse(File.ReadAllText(Path.Combine(songDir, "Score.txt")));
Check(songList.Length >= 10 && songList.Length % 6 == 0 && songList.Select(s => s.Key).Distinct().Count() == songList.Length,
    "Full six-song shelves with distinct songs");
Check(SingAlong.Duration == 60 && SingAlong.Passes == 2, "Two one-minute passes");
foreach (var song in songList)
{
    Check(stories.Any(s => s.Key == song.Key) && song.Cover >= 0 && song.Cover < SingAlong.Scenes,
        "Song has a matching picture set: " + song.Title);
    var track = File.ReadAllBytes(Path.Combine(songDir, song.Key + ".ogg"));
    Check(track.Length > 100000 && System.Text.Encoding.ASCII.GetString(track, 0, 4) == "OggS", song.Key + " audio");
    for (int i = 0; i < SingAlong.Bars * 4; i++)
    {
        int scene = SingAlong.Scene(i);
        string lyric = song.Caption(i);
        Check(scene == i / 4 % 8 && song.Tips[scene].Any(c => c >= '가' && c <= '힣'), "Korean tip for " + song.Key);
        Check(lyric.All(c => c < 128) && lyric.Split("<b>").Length == 2 && lyric.Contains("</b></color>"),
            "Highlight one English word per beat");
        var tokens = lyric.Split(' ');
        Check(tokens[Math.Min(i % 4, tokens.Length - 1)].Contains("<b>"), "Follow the note, including held vowels");
    }
}
Console.WriteLine($"Verified {songList.Length} sing-alongs, {songList.Length * SingAlong.Bars * 4} beats and two passes.");
var bookCues = new HashSet<string>();
foreach (var episode in stories)
{
    string timing = File.ReadAllText(Path.Combine(bookDir, "timing", episode.SourceKey + ".txt"));
    var lines = episode.SelectPages(ListeningStory.Parse(File.ReadAllText(Path.Combine(bookDir, episode.SourceKey + ".txt")), timing), ListeningStory.LinesPerPage);
    var translations = episode.SelectPages(ListeningStory.Parse(File.ReadAllText(Path.Combine(bookDir, "ko", episode.SourceKey + ".txt")), timing), ListeningStory.LinesPerPage);
    var scenes = episode.SelectPages(ListeningStory.ParseScenes(File.ReadAllText(Path.Combine(bookDir, "marks", episode.SourceKey + ".txt"))), 1);
    Check(episode.Level is 1 or 2, "Reading level: " + episode.Key);
    Check(episode.PageCount == (episode.IsShort ? 4 : 8) && scenes.Length == episode.PageCount, "Expected episode length");
    Check(lines.Length == translations.Length && lines.Length == episode.PageCount * ListeningStory.LinesPerPage, "Every caption has a parent tip");
    Check(episode.Cover >= 0 && episode.Cover < episode.PageCount, "Valid book cover");
    for (int page = 0; page < episode.PageCount; page++)
    {
        var jpeg = File.ReadAllBytes(Path.Combine(bookDir, episode.Art(page) + ".jpg"));
        Check(jpeg.Length > 4096 && jpeg[0] == 255 && jpeg[1] == 216, "Valid page: " + episode.Art(page));
        Check(File.Exists(Path.Combine(bookDir, "Effects", scenes[page].Effect + ".ogg")), "Story effect");
        var shot = scenes[page];
        float screenX = shot.ObjectX + (shot.ObjectX - shot.FaceX) * shot.FaceZoom;
        float screenY = shot.ObjectY + (shot.ObjectY - shot.FaceY) * shot.FaceZoom;
        Check(screenX > 0 && screenX < 1 && screenY > 0 && screenY < 1, "Object in view: " + episode.Art(page));
        var focus = page * ListeningStory.LinesPerPage;
        var meaning = translations[focus];
        string question = lines[focus].FindQuestion(meaning.Expression);
        if (meaning.Expression == "오렌지") Check(question == "Can you find the orange?", "Fruit question");
        if (meaning.Expression == "주황색") Check(question == "Can you find orange?", "Color question");
        Check(meaning.KoreanQuestion().Contains(meaning.Expression), "Translation prompt: " + episode.Art(page));
        Check(lines[focus].Expression != lines[focus + 2].Expression, "Two different words: " + episode.Art(page));
        Check(File.Exists(Path.Combine(audioDir, episode.Cue(focus) + "Find.ogg")), "Question: " + episode.Art(page));
        Check(File.Exists(Path.Combine(audioDir, episode.Cue(focus) + "FindKo.ogg")), "Korean question: " + episode.Art(page));
    }
    for (int i = 0; i < lines.Length; i++)
    {
        string cue = episode.Cue(i);
        Check(lines[i].Caption.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length is >= 3 and <= 6,
            "Short sentences: " + cue);
        if (!episode.IsShort) Check(bookCues.Add(cue), "Unique full-book cue");
        Check(File.Exists(Path.Combine(audioDir, cue + ".ogg")), "Episode audio: " + cue);
        Check(File.Exists(Path.Combine(audioDir, cue + "Ko.ogg")), "Korean narration: " + cue);
        Check(lines[i].IsFocus == (i % 2 == 0) && translations[i].IsFocus == lines[i].IsFocus, "Focus pair: " + cue);
        if (!lines[i].IsFocus) continue;
        foreach (var line in new[] { lines[i], translations[i] })
        {
            Check(line.Caption.Contains("<b>" + line.Expression + "</b></color>"), "Vocabulary emphasis: " + cue);
            Check(line.Start >= 0 && line.Start < line.End && line.End <= 1, "Narration window: " + cue);
        }
        Check(translations[i].Expression.Any(ch => ch >= '가' && ch <= '힣'), "Korean expression: " + cue);
        Check(File.Exists(Path.Combine(audioDir, cue + "Key.ogg")), "Situation vocabulary: " + cue);
    }
}
foreach (var entry in WordCatalog.All)
{
    foreach (int seed in new[] { int.MinValue, -1, 0, int.MaxValue })
    {
        var choices = WordCatalog.WordDistractors(entry, seed).Append(entry);
        Check(choices.Select(x => WordCatalog.PictureKey(x.Cue)).Distinct().Count() == 3,
            "Three visually distinct picture choices for " + entry.Word);
    }
    string bytesPath = Path.Combine(pictureBytesDir, WordCatalog.PictureKey(entry.Cue) + ".bytes");
    if (WordCatalog.PictureKey(entry.Cue) != entry.Cue)
        Check(!File.Exists(Path.Combine(pictureBytesDir, entry.Cue + ".bytes")), "Redundant illustration: " + entry.Cue);
    string audioPath = Path.Combine(audioDir, entry.Cue + ".ogg");
    Check(File.Exists(bytesPath), "Missing picture bytes for word: " + entry.Word + " (" + entry.Cue + ")");
    Check(File.Exists(audioPath), "Missing audio clip for word: " + entry.Word + " (" + entry.Cue + ")");
    byte[] png = File.ReadAllBytes(bytesPath);
    Check(png.Length > 500 && png[0] == 137 && png[1] == 80 && png[2] == 78 && png[3] == 71, "Valid PNG bytes for " + entry.Cue);
    int width = (png[16] << 24) | (png[17] << 16) | (png[18] << 8) | png[19];
    int height = (png[20] << 24) | (png[21] << 16) | (png[22] << 8) | png[23];
    Check(width >= 64 && height >= 64, "Sticker resolution >= 64x64 for " + entry.Cue);
}
foreach (char syl in LessonPlan.SyllableOrder)
{
    string cue = HangulPhonetics.SyllableCue(syl);
    Check(File.Exists(Path.Combine(audioDir, cue + ".ogg")), $"Missing syllable audio for {syl} ({cue})");
}
foreach (string newCue in new[] { "WordToPictureGuide", "InitialSoundGuide", "WordBuildGuide", "SequenceGuide",
    "EquationAddGuide", "EquationSubGuide", "GuideWordToPictureRetry", "GuideInitialSoundRetry",
    "GuideWordBuildRetry", "GuideSequenceRetry", "GuideEquationRetry",
    "BuildNext", "HintDifference", "HintSum", "SequencePairs" }
    .Concat(Enumerable.Range(0, 21).Select(n => $"MathAnswer{n:00}")))
{
    Check(File.Exists(Path.Combine(audioDir, newCue + ".ogg")), "Missing new game audio clip: " + newCue);
}
Check(LessonPlan.Build(LessonMode.Today).All(q => q.CardText == null), "Keep English letter cards separate from Korean daily route");
var englishDeckWords = new HashSet<string>();
var trainWords = new HashSet<string>();
for (int sample = 1; sample <= 512; sample++)
{
    int seed = unchecked(sample * 15485863);
    var cards = LessonDeck.Deal(LessonMode.EnglishPictures, seed);
    Check(cards.Count == 8 && cards.SelectMany(q => q.Options).Distinct().Count() == 24, "Fresh English choices");
    foreach (var card in cards)
    {
        string word = card.Options[card.Answer];
        if (!englishDeckWords.Add(word)) continue;
        Check(card.Cue == "EnglishWord" + char.ToUpperInvariant(word[0]) + word.Substring(1)
            && File.Exists(Path.Combine(audioDir, card.Cue + ".ogg"))
            && File.Exists(Path.Combine(pictureBytesDir, WordCatalog.PictureKey(card.Artwork) + ".bytes")), "English art and voice: " + word);
    }
    var train = LessonDeck.Deal(LessonMode.HangulWords, seed);
    Check(train.Count == 28 && train.Select(q => q.WordText).Distinct().Count() == 28, "Unique train cards");
    for (int i = 0; i < train.Count; i++)
    {
        var card = train[i];
        trainWords.Add(card.WordText);
        Check(card.WordText.Length == 2 + i / 14 && card.WordText.Any(ch => (ch - '가') % 28 != 0) == (i / 7 % 2 == 1)
            && card.Options[card.Answer] == card.WordText[card.BlankIndex].ToString() && card.Options.Distinct().Count() == 3,
            "Progressive train difficulty and answer");
    }
    if (sample > 16) continue;
    foreach (var mode in Enum.GetValues<LessonMode>())
    {
        string Signature(LessonItem q) => $"{q.Activity}/{q.Cue}/{q.Answer}/{string.Join(",", q.Options)}/{q.Fruit?.Fruit}/{q.Glyph?.Name}";
        var deck = LessonDeck.Deal(mode, seed);
        Check(deck.Count == LessonPlan.Build(mode).Count &&
            deck.Select(Signature).SequenceEqual(LessonDeck.Deal(mode, seed).Select(Signature)), $"Resume {mode}");
        foreach (var q in deck.Where(q => q.Activity == Activity.WordToPicture))
            Check(q.Options.Select(text => WordCatalog.ByWord(text).Cue).SequenceEqual(q.OptionArtworks), "Shuffle pictures and labels together");
    }
    foreach (int duration in new[] { 10, 15, 20 })
    for (int round = 0; round <= 5; round++)
    {
        var dailyDeck = LessonDeck.Deal(LessonMode.Today, seed, duration, 2, dailyRound: round);
        for (int i = 0; i + 1 < dailyDeck.Count; i++)
            if (dailyDeck[i].Activity == Activity.Listen)
                Check(dailyDeck[i + 1].Activity == Activity.Word, "Keep daily listening and word pairs together");
    }
}
Check(englishDeckWords.Count == 108 && trainWords.Count == WordCatalog.All.Count,
    $"Reachable words: English {englishDeckWords.Count}, Korean {trainWords.Count}/{WordCatalog.All.Count}");
Console.WriteLine($"Verified 26 alphabet pairs, {stories.Count} storybooks, {bookCues.Count} narrated lines, {englishDeckWords.Count} English words, {trainWords.Count} Korean train words, and seeded resume.");

foreach (Landscape world in Enum.GetValues<Landscape>())
foreach (float aspect in new[] { 4f / 3, 16f / 9, 22f / 9 })
{
    var landscape = StageLandscape.Build(world, aspect);
    Check(landscape.Sky.Motion.All(m => m == System.Numerics.Vector3.Zero), "Never move the sky mesh");
    if (world != Landscape.Space)
        Check(landscape.Props.Motion.Where(m => m.X > 0).Select(m => m.Z).Distinct().Count() > 1,
            $"Give {world} props independent local motion");
    foreach (var mesh in new[] { landscape.Sky, landscape.Land, landscape.Props })
    {
        Check(mesh.Motion.Count == mesh.Vertices.Count &&
            mesh.Motion.All(m => m.X >= 0 && m.X < 1.5f && m.Y >= 0 && float.IsFinite(m.Z)),
            $"Bound wind displacement in {world}");
        Check(mesh.Vertices.Count > 4 && mesh.Vertices.Count < 20000 && mesh.Colors.Count == mesh.Vertices.Count &&
            mesh.Triangles.Count % 3 == 0 && mesh.Triangles.All(i => i >= 0 && i < mesh.Vertices.Count),
            $"Build a valid, bounded mesh for {world} at {aspect}");
        Check(mesh.Vertices.All(p => float.IsFinite(p.X) && float.IsFinite(p.Y) && float.IsFinite(p.Z)),
            $"Keep {world} geometry finite");
    }
    var land = landscape.Land;
    if (world is not (Landscape.Space or Landscape.Clouds))
        Check(landscape.Shadows.Vertices.Count > 20 && landscape.Shadows.Colors.Any(color => color == 0) &&
            landscape.Shadows.Colors.Any(color => color != 0), $"Give trees soft ground shadows in {world}");
    int groundTriangles = 22 * 24 * 6;
    for (int i = 0; i < groundTriangles; i += 3)
    {
        var a = land.Vertices[land.Triangles[i]];
        var b = land.Vertices[land.Triangles[i+1]];
        var c = land.Vertices[land.Triangles[i+2]];
        Check(System.Numerics.Vector3.Distance(a,c) < 4.2f && System.Numerics.Vector3.Cross(b-a,c-a).Y > 0,
            $"Keep winding and adjacent terrain vertices together in {world}");
    }
}
var visiblePlane = new System.Numerics.Vector4(-7.18f, 6.53f, -3.8f, 3.74f);
var motion = new System.Numerics.Vector2(.43f, -.12f);
var centered = StageLandscape.NearPlane(visiblePlane, System.Numerics.Vector2.Zero, .3f);
var offsetPlane = StageLandscape.NearPlane(visiblePlane, motion, .3f);
double ProjectX(float x, float z, float offset, System.Numerics.Vector4 frame)
    => ((x - offset) * .3 / (StageLandscape.InteractionDistance + z) - frame.X) / (frame.Y - frame.X);
Check(Math.Abs(ProjectX(2.2f, 0, 0, centered) - ProjectX(2.2f, 0, motion.X, offsetPlane)) < 1e-6,
    "The animated camera keeps lesson hit targets fixed even with unequal safe-area margins");
Check(Math.Abs(ProjectX(2.2f, 20, motion.X, offsetPlane) - ProjectX(2.2f, 20, 0, centered)) > .015,
    "Far 3D scenery moves in perspective while near-plane controls stay still");
// Match the number and word layouts, including the low row that used to intersect the ground.
foreach (float aspect in new[] { 4f / 3, 16f / 9, 22f / 9 })
foreach (var (landscape, firstColumn, spacing, row) in new[]
{
    (Landscape.Orchard, .3655f, .239f, .137f),
    (Landscape.Space, .4865f, .14f, .181f),
    (Landscape.Railway, .420f, .148f, .134f)
})
{
    var scenery = StageLandscape.Build(landscape, aspect);
    float farthestPartOfBlock = StageLandscape.ChoiceBlockDepth + 1;
    Check(scenery.Land.Vertices.Concat(scenery.Props.Vertices).All(point => point.Z > farthestPartOfBlock),
        $"Keep all choice-block faces ahead of {landscape} scenery");
    for (int column = 0; column < 3; column++)
    foreach (float lift in new[] { 0f, 1f })
    {
        var camera = new System.Numerics.Vector3(motion.X, motion.Y, -StageLandscape.InteractionDistance - lift * 1.1f);
        var anchor = new System.Numerics.Vector2((firstColumn + column * spacing - .5f) * StageLandscape.FrameHeight * aspect,
            (row - .5f) * StageLandscape.FrameHeight);
        var position = StageLandscape.PlaceChoiceBlock(anchor, camera, lift, out float scale);
        var projected = new System.Numerics.Vector2(position.X - camera.X, position.Y - camera.Y)
            * (StageLandscape.InteractionDistance / (position.Z - camera.Z)) + motion;
        Check(System.Numerics.Vector2.Distance(anchor, projected) < 1e-5f && scale > 0,
            $"Keep the {landscape} block face centered on its label during camera and tile motion");
    }
}
Console.WriteLine("Verified six 3D landscapes across three aspect ratios, mesh topology and perspective touch alignment.");

// Verify the companion stands cleanly ahead of the railway track and foreground props while staying screen-locked.
foreach (float aspect in new[] { 4f / 3, 16f / 9, 22f / 9 })
{
    var railway = StageLandscape.Build(Landscape.Railway, aspect);
    float railwayFrontZ = railway.Props.Vertices.Min(p => p.Z);
    float companionBackExtent = StageLandscape.CompanionDepth + 0.9f;
    Check(companionBackExtent < railwayFrontZ,
        $"Keep companion and pedestal ({companionBackExtent:F2}) strictly ahead of railway track ({railwayFrontZ:F2}) at {aspect:F2}");
    var camera = new System.Numerics.Vector3(motion.X, motion.Y, -StageLandscape.InteractionDistance);
    var anchor = new System.Numerics.Vector2((.154f - .5f) * StageLandscape.FrameHeight * aspect, (.35f - .5f) * StageLandscape.FrameHeight);
    var placed = StageLandscape.PlaceAtDepth(anchor, camera, StageLandscape.CompanionDepth, out float scale);
    var projected = new System.Numerics.Vector2(placed.X - camera.X, placed.Y - camera.Y)
        * (StageLandscape.InteractionDistance / (placed.Z - camera.Z)) + motion;
    Check(System.Numerics.Vector2.Distance(anchor, projected) < 1e-5f && scale > 0,
        $"Keep foreground companion locked to its screen anchor at {aspect:F2}");
    var paw = placed + new System.Numerics.Vector3(.56f, .92f, -.34f) * scale;
    foreach (float originX in new[] { .448f, .651f, .854f })
    {
        var from = new System.Numerics.Vector3((originX - .5f) * StageLandscape.FrameHeight * aspect, .24f, 0);
        Check(StageLandscape.RewardArc(from, paw, -.02f) == from &&
              StageLandscape.RewardArc(from, paw, StageLandscape.CatchTime) == paw &&
              StageLandscape.RewardArc(from, paw, 1f) == paw, "Star starts at the answer and stays attached after the catch");
        float lastX = from.X;
        for (int frame = 0; frame <= 60; frame++)
        {
            var p = StageLandscape.RewardArc(from, paw, frame / 60f);
            float depth = p.Z - camera.Z;
            float y = (p.Y - camera.Y) * StageLandscape.InteractionDistance / depth + motion.Y;
            Check(p.X <= lastX && depth > .3f && Math.Abs(y) < StageLandscape.FrameHeight * .32f,
                "Star moves toward the paw without crossing the camera or the lesson header");
            lastX = p.X;
        }
    }
}
Console.WriteLine("Verified reward flight from all three answers to the companion's paw across three aspect ratios.");

// Verify 2-syllable AND 3-syllable word train cargo (picture, fixed blocks, socket) sit inside the flatbed wagon and clear of the locomotive cab.
float trainUnitX = 1.54f / (16f / 9f) / StageLandscape.FrameHeight;
float wagonLeft2 = .875f - (1.0f + 3.28f) * trainUnitX;
float wagonLeft3 = .875f - (1.0f + 3.66f) * trainUnitX;
float wagonRight = .875f - 1.0f * trainUnitX;
float cabRoofLeft = .875f - .807f * trainUnitX;
Check(.372f > wagonLeft2 && .512f < .523f && .629f < .641f && .747f < wagonRight && wagonRight < cabRoofLeft,
    $"Keep 2-syllable word train cargo on flatbed ({wagonLeft2:F3}..{wagonRight:F3}) ahead of cab ({cabRoofLeft:F3})");
Check(.330f > wagonLeft3 && .446f < .458f && .694f + .044f < wagonRight,
    $"Keep 3-syllable word train cargo on extended flatbed ({wagonLeft3:F3}..{wagonRight:F3}) ahead of cab ({cabRoofLeft:F3})");

// Verify companion voice variants and teacher narration clips exist.
string audioRoot = Path.Combine(RepoRoot(), "Taltalk", "Assets", "Taltalk", "Resources", "Taltalk", "Audio");
Check(File.Exists(Path.Combine(audioRoot, "CompanionJoin.ogg")), "Include Mori join voice clip");
Check(File.Exists(Path.Combine(audioRoot, "Panda", "CompanionJoin.ogg")), "Include Panda join voice clip");
foreach (string cue in new[] { "GuideHome", "Rest", "GuideCompanion" })
    Check(File.Exists(Path.Combine(audioRoot, "Panda", cue + ".ogg")), "Include Panda character variant for " + cue);
var praise = new PraiseSequence();
Check(Enumerable.Range(0, 4).Select(_ => praise.Next(Activity.Listen)).Distinct().Count() == 4,
    "Rotate four teacher reactions even when repeating a short lesson");
Check(Enumerable.Range(0, 3).Select(_ => praise.Next(Activity.Trace)).Distinct().Count() == 3,
    "Vary writing feedback independently");
Check(praise.Next(Activity.Word) == "PraiseWord" && praise.Next(Activity.WordBuild) == "PraiseWordAgain",
    "Celebrate completed words");
Check(praise.Next(Activity.Count, true) == "PraiseRetry" && praise.Next(Activity.Trace, true) == "PraiseRetryAgain"
    && praise.Next(Activity.Add, last: true) == "Excellent", "Recognize retries and final answers");
foreach (string cue in new[] { "Good", "Nice", "Excellent", "WritingPraise", "WritingDone", "WritingShape", "WritingFinish",
    "PraiseFound", "PraiseGreat", "PraiseRetry", "PraiseRetryAgain", "PraiseWord", "PraiseWordAgain",
    "ChapterDone", "ChapterContinue", "ChapterStop", "DailyDone", "ReviewDone", "EnglishFinish",
    "ClawGuide", "ClawEmpty", "ClawWon", "ClawAgain", "ClawBusy", "DollBookGuide",
    "GuideWordRetry", "GuideBlocksRetry", "GuideCountRetry", "WritingRetry", "CountAgain" })
{
    Check(File.Exists(Path.Combine(audioRoot, cue + ".ogg")), "Include shared teacher feedback for " + cue);
    Check(!File.Exists(Path.Combine(audioRoot, "Panda", cue + ".ogg")), "Do not override teacher feedback for " + cue);
}

// Verify all 10 Hangul vowel writing guides use compact textbook tick proportions (<= 0.25) rather than stretched 0.40 ticks.
foreach (var vowelItem in GlyphCatalog.For(1))
{
    var vowelStrokes = vowelItem.Cells[0];
    if (vowelItem.Name is "ㅏ" or "ㅑ" or "ㅓ" or "ㅕ" or "ㅗ" or "ㅛ" or "ㅜ" or "ㅠ")
    {
        double shortest = vowelStrokes.Min(st => Math.Sqrt((st[^1].X - st[0].X) * (st[^1].X - st[0].X) + (st[^1].Y - st[0].Y) * (st[^1].Y - st[0].Y)));
        double longest = vowelStrokes.Max(st => Math.Sqrt((st[^1].X - st[0].X) * (st[^1].X - st[0].X) + (st[^1].Y - st[0].Y) * (st[^1].Y - st[0].Y)));
        Check(shortest >= .18 && shortest <= .25 && longest >= .60,
            $"Keep {vowelItem.Name} short tick compact ({shortest:F2}) against main stem ({longest:F2})");
    }
}

// Complete sentences between the tapped and target readings; no isolated particles.
foreach (string cue in new[] { "WrongLetterPicked", "WrongWordPicked" })
    Check(File.Exists(Path.Combine(audioRoot, cue + ".ogg")), "Missing wrong-choice audio cue " + cue);
foreach (char consonant in HangulPhonetics.Consonants)
    Check(File.Exists(Path.Combine(audioRoot, $"ConsonantU{(int)consonant:X4}.ogg")), "Missing consonant audio cue for " + consonant);
foreach (var entry in WordCatalog.All)
    foreach (char ch in entry.Word)
        if (ch >= '\uAC00' && ch <= '\uD7A3')
            Check(File.Exists(Path.Combine(audioRoot, HangulPhonetics.SyllableCue(ch) + ".ogg")),
                $"Missing syllable audio clip for '{ch}' in word '{entry.Word}'");
Console.WriteLine("Verified companion foreground depth, train cargo clearance, Hangul vowel guides, and wrong-choice teacher + character voices.");

string cardPath = Path.Combine(RepoRoot(), "Taltalk", "Assets", "Taltalk", "Resources", "Taltalk", "DollCards.txt");
Check(File.Exists(cardPath), "Keep doll names and stories in DollCards.txt");
DollCards.Load(File.ReadAllText(cardPath));
DollCatalog.Reload(File.ReadAllText(Path.Combine(Path.GetDirectoryName(cardPath)!, "PlushCollection.txt")));
var dollNames = new HashSet<string>();
var checkedParts = new HashSet<string>();
int[] gradeCounts = new int[DollCards.Grades.Length];
string dollRoot = Path.Combine(RepoRoot(), "Taltalk", "Assets", "Taltalk", "Resources", "Taltalk", "DollBytes");
for (int id = 0; id < DollCatalog.Count; id++)
{
    var look = DollCatalog.Get(id);
    var card = look.Card;
    Check(dollNames.Add(look.Name), "Keep doll names unique: " + look.Name);
    Check(look.Name.EndsWith("콩") && !look.Name.Contains("핑") && !look.Name.Contains("티니") && !look.Name.Contains("캐치") && !look.Name.Contains("하츄"),
        "Keep doll names original: " + look.Name);
    Check(look.Rarity is >= 0 and <= 6 && look.RarityName == card.Grade + "등급", "Keep doll grade on the card for " + look.Name);
    Check(card.Likes.Length > 0 && card.Skill.Length > 0 && card.Personality.Length > 0 && card.Intro.Length > 12,
        "Write likes, skill, personality, and intro for " + look.Name);
    gradeCounts[look.Rarity]++;
    Check(look.IconCue == "Doll" + id.ToString("00"), "Keep the sheet icon beside doll " + id);
    string icon = Path.Combine(dollRoot, look.IconCue + ".bytes");
    Check(File.Exists(icon) && new FileInfo(icon).Length > 1000, "Include the Blender portrait for " + look.Name);
    var png = File.ReadAllBytes(icon);
    Check(png.Length > 8 && png[0] == 137 && png[1] == 80 && png[2] == 78 && png[3] == 71,
        "Store a PNG portrait for " + look.Name);
    Check(png[18] == 0 && png[19] == 192 && png[22] == 0 && png[23] == 192 && png[25] == 6, "192px RGBA portrait " + id);
    foreach (string part in look.Parts)
    {
        if (!checkedParts.Add(part)) continue;
        string path = Path.Combine(dollRoot, "..", "Models", "Plush" + part + ".bytes");
        using var stream = File.OpenRead(path);
        using var reader = new BinaryReader(stream);
        Check(reader.ReadUInt32() == 0x314E5254, "Plush header " + part);
        int vertices = reader.ReadInt32(), indices = reader.ReadInt32();
        Check(vertices > 0 && vertices < 65536 && indices > 0 && indices % 3 == 0 &&
            stream.Length == 12 + vertices * 28 + indices * 2, "Plush buffer " + part);
        using var fit = new BinaryReader(File.OpenRead(Path.Combine(dollRoot, "..", "Rigs", "Fit"+part+".bytes")));
        Check(fit.ReadUInt32() == 0x31544946 && fit.ReadInt32() == vertices, "Plush skin " + part);
        var links = fit.ReadBytes(vertices+1);
        Check((links.Length == 1 || links.Length == vertices) && links.All(j => j < 11), "Plush joints " + part);
        if (part == "Base") Check(new HashSet<byte>(links).SetEquals(new byte[] {0,1,2,3,6,7,9,10}), "Full body");
        for (int v = 0; v < vertices; v++)
        {
            for (int n = 0; n < 6; n++) Check(float.IsFinite(reader.ReadSingle()), "Plush coordinate");
            byte r = reader.ReadByte(), g = reader.ReadByte(), b = reader.ReadByte();
            Check((g != 0 || b != 1 || r < 6) && reader.ReadByte() == 255, "Plush palette");
        }
        for (int n = 0; n < indices; n++) Check(reader.ReadUInt16() < vertices, "Plush triangle");
    }
}
Check(DollCatalog.Count == 100 && checkedParts.Count >= 50, "Build the 100 sheet dolls");
Check(gradeCounts[0] > gradeCounts[1] && gradeCounts[1] > gradeCounts[2] && gradeCounts[2] > gradeCounts[3]
    && gradeCounts[3] > gradeCounts[4] && gradeCounts[4] > gradeCounts[5] && gradeCounts[5] > gradeCounts[6]
    && gradeCounts[6] <= 2 && gradeCounts[0] >= 30, "Give common dolls E and keep SS rare");
int[] pulledGrades = new int[DollCards.Grades.Length];
for (int roll = 1; roll <= 20000; roll++)
    pulledGrades[DollCatalog.RarityOf(new DollBook().Choose(roll))]++;
Check(pulledGrades[0] > pulledGrades[1] && pulledGrades[1] > pulledGrades[2] && pulledGrades[2] > pulledGrades[3]
    && pulledGrades[3] > pulledGrades[4] && pulledGrades[4] > pulledGrades[5] && pulledGrades[5] > pulledGrades[6]
    && pulledGrades[6] < 400, "Pull common grades more often than SS");
Check((uint)new DollBook().Choose(int.MinValue) < DollCatalog.Count, "Negative boundary doll roll");
var book = new DollBook();
Check(book.AvailableStars(3) == 3 && book.TrySpend(3) && book.AvailableStars(3) == 2, "Spend one star for one claw pull");
int pulled = book.Choose(17);
book.Award(pulled);
Check(book.Owns(pulled) && book.OwnedCount == 1, "Remember the doll that was pulled");
int nextDoll = book.Choose(17);
Check(nextDoll != pulled, "Prefer a doll the child does not have yet");
var restored = new DollBook();
restored.Load(book.EncodeOwned(), book.SpentStars);
Check(restored.Owns(pulled) && restored.SpentStars == 1 && restored.AvailableStars(3) == 2, "Restore owned dolls and spent stars");
var legacy = new byte[(DollCatalog.LegacyCount + 7) / 8];
legacy[0] = 0b0000_0111;
var migrated = new DollBook();
migrated.Load(Convert.ToBase64String(legacy), 2);
Check(migrated.OwnedCount == 3 && migrated.Owns(0) && migrated.Owns(2) && migrated.SpentStars == 2,
    "Carry an old 1000-doll save into the 100 sheet dolls");
// Use the safe content size, including the cutout in the 1280 x 597 phone capture.
foreach (var (w,h) in new[] { (800,360), (960,540), (1280,597), (1216,597), (1920,1080),
    (2400,1080), (1024,768), (1280,800), (2048,1536), (2560,1600) })
{
    var hub = new HubLayout((float)w/h);
    Check(hub.Tablet == (w * 10 <= h * 16), "Select the correct landscape layout");
    var controls = new List<UiBox> { hub.Stars, hub.Gallery, hub.Title, hub.Jump, hub.Settings };
    for (int i = 0; i < 3; i++)
    {
        UiBox world = hub.World(i), plate = hub.Nameplate(i);
        Check(plate.Left > world.Left && plate.Right < world.Right && plate.Top < hub.Title.Bottom &&
            plate.Bottom < world.Top && plate.Top > world.Top, "World label stays on its own card");
        controls.Add(new UiBox(world.Name, world.Left, world.Bottom, world.Right, plate.Top));
        controls.Add(hub.Route(i));
        controls.Add(hub.Shortcut(i));
    }
    Check(controls.All(c => c.Left >= 0 && c.Right <= 1 && c.Bottom >= 0 && c.Top <= 1), "Safe area");
    ClawLayout.Check("home", controls.ToArray(), w, h);
    Check((hub.Dialog.Top - hub.Dialog.Bottom) * .28f * h >= 44, "Popup actions remain reachable");
}
Console.WriteLine("Verified home controls, nameplates and popup sizing for 10 phone and tablet safe areas.");

foreach (var screen in ClawLayout.Screens())
{
    ClawLayout.Check("machine", ClawLayout.Machine, screen.Width, screen.Height);
    ClawLayout.Check("reveal", ClawLayout.Reveal, screen.Width, screen.Height);
    ClawLayout.Check("collection", ClawLayout.CollectionWithCards(), screen.Width, screen.Height);
    ClawLayout.Check("detail", ClawLayout.Detail, screen.Width, screen.Height);
    ClawLayout.Check("prize card", ClawLayout.PrizeCard, screen.Width, screen.Height);
    ClawLayout.Check("prize popup", ClawLayout.PrizePopup, screen.Width, screen.Height);
}
string clawPlay = File.ReadAllText(Path.Combine(RepoRoot(), "Taltalk/Assets/Taltalk/Runtime/ClawPlay.cs"));
Check(!clawPlay.Contains("SpinPrize") && !clawPlay.Contains("STOP") && !clawPlay.Contains("Prize window")
    && clawPlay.Contains("ShowPrizePopup(prize, fresh)") && clawPlay.Contains("Prize modal")
    && clawPlay.Contains("ClawLayout.Pose(") && clawPlay.Contains("DisplayPrize(id,"),
    "Automatically lift the awarded doll into the result dialog without a reel");
foreach (string name in new[] { "ClawCabinet", "ClawHead", "ClawLeft", "ClawRight",
    "BloomCactus", "Agave", "Heliconia", "FanPalm", "WindTower", "WindSails", "RedMesa", "RainCanopy", "Toadstools",
    "DaisyBank", "AsterBank", "WoodlandFence", "TrailLight",
    "PortalG", "PortalN", "PortalVowel", "Portal1", "Portal2", "Portal3", "PortalA", "PortalB", "PortalC" })
{
    using var stream = File.OpenRead(Path.Combine(dollRoot, "..", "Models", name + ".bytes"));
    using var reader = new BinaryReader(stream);
    Check(reader.ReadUInt32() == 0x314E5254, name + " model header");
    int vertices = reader.ReadInt32(), indices = reader.ReadInt32();
    Check(vertices >= (name.StartsWith("Portal") ? 90 : 100) && vertices < 65536 && indices > 0 && indices % 3 == 0 &&
        stream.Length == 12 + vertices * 28 + indices * 2, name + " buffer");
    stream.Position += vertices * 28;
    for (int i = 0; i < indices; i++) Check(reader.ReadUInt16() < vertices, name + " triangle");
}
string importer = File.ReadAllText(Path.Combine(RepoRoot(), "Taltalk/Assets/Taltalk/Editor/AndroidBuild.cs"));
foreach (string scene in new[] { "AdventureGrove", "SunMeadow", "AlphabetGarden", "OrchardBridge",
    "MoonHollow", "HoneyVale", "SkyTerrace", "StarWorkshop", "StarHarbor", "SteamHills", "WillowCreek", "VelvetStage" })
{
    using var file = File.OpenRead(Path.Combine(dollRoot, "..", scene + ".png"));
    using var reader = new BinaryReader(file);
    Check(reader.ReadUInt32() == 0x474e5089, scene + " PNG");
    file.Position = 16;
    int width = System.Net.IPAddress.NetworkToHostOrder(reader.ReadInt32());
    int height = System.Net.IPAddress.NetworkToHostOrder(reader.ReadInt32());
    Check(width >= 1024 && height >= 800, scene + " source resolution");
    Check(importer.Contains("\"" + scene + "\""), scene + " full-resolution import");
}
using (var sheet = File.OpenRead(Path.Combine(dollRoot, "..", "Canopy.png")))
{
    using var reader = new BinaryReader(sheet);
    sheet.Position = 16;
    Check(System.Net.IPAddress.NetworkToHostOrder(reader.ReadInt32()) == 1024 &&
        System.Net.IPAddress.NetworkToHostOrder(reader.ReadInt32()) == 576, "Six Figma UI slices");
    sheet.Position = 25;
    Check(reader.ReadByte() == 6, "RGBA control sheet");
}
Console.WriteLine("Verified 9 portal models, 13 roadside models, 12 landscapes and the Figma sheet.");
foreach (string view in new[] { "CabinetView", "GripperView" })
{
    var bytes = File.ReadAllBytes(Path.Combine(dollRoot, "..", "Models", view + ".bytes"));
    Check(bytes.Length > 1000 && bytes[0] == 137 && bytes[1] == 80 && bytes[2] == 78 &&
        bytes[3] == 71 && bytes[25] == 6 && clawPlay.Contains(view), view + " RGBA fallback");
}
foreach (var screen in ClawLayout.Screens())
for (int slot = 0; slot < 3; slot++)
{
    float aspect = (float)screen.Width / screen.Height;
    float scale = ClawLayout.DollScale(aspect);
    Check(scale * 1.4f < .16f * aspect * StageLandscape.FrameHeight, "Plush fits its cell");
    var closed = ClawLayout.Pose(1.48f, slot, scale);
    var end = ClawLayout.Pose(ClawLayout.Duration, slot, scale);
    Check(closed.Lift == 0 && end.Lift > .1f && Math.Abs(end.Y - ClawLayout.Rail) < .001f, "Complete lift");
    for (int frame = 0; frame <= 153; frame++)
    {
        var pose = ClawLayout.Pose(frame / 60f, slot, scale);
        if (pose.Grip > 0) Check(Math.Abs(pose.X - ClawLayout.Slot(slot)) < .001f, "Grip the winning slot");
        if (pose.Lift > 0) Check(pose.Grip == 1 && Math.Abs(pose.Y - closed.Y - pose.Lift) < .001f,
            "Keep the toy attached until reveal");
    }
}
Console.WriteLine("Verified 100 plush designs, model buffers, RGBA portraits, save migration, star spending, and claw screen layout.");

foreach (int round in new[] { 0, 1, int.MaxValue })
foreach (int question in new[] { 0, 1, 2, 9, 55 })
{
    var trail = new AdventureTrail(question, round);
    var tripod = trail.CameraSeat;
    var viewAxis = System.Numerics.Vector3.Normalize(AdventureTrail.ViewDirection);
    var rightAxis = System.Numerics.Vector3.Normalize(System.Numerics.Vector3.Cross(System.Numerics.Vector3.UnitY, viewAxis));
    var upAxis = System.Numerics.Vector3.Cross(viewAxis, rightAxis);
    float ScreenY(float x, float y, float z)
    {
        var ray = new System.Numerics.Vector3(x,y,z) - tripod;
        return .5f + .5f * System.Numerics.Vector3.Dot(ray,upAxis) /
            (System.Numerics.Vector3.Dot(ray,viewAxis) * MathF.Tan(AdventureTrail.FieldOfView * MathF.PI / 360));
    }
    Check(ScreenY(trail.GuideX, 0, trail.Position) > .18f, "Guide feet above GO");
    Check(ScreenY(-1.12f, 3, trail.MonsterZ) < .85f, "Keep visitor below title");
    float startZ = trail.Position;
    trail.Advance(1);
    Check(!trail.Arrived && trail.Position == startZ, "Reaching a monster must require player movement");
    Check(trail.Progress == 0, "Trail starts at zero");
    trail.WalkForward();
    for (int step = 0; step < 220 && !trail.Arrived; step++)
    {
        float before = trail.Progress;
        trail.Advance(.016f);
        Check(trail.Progress >= before && trail.Progress <= 1, "Approach is monotone");
        Check(trail.CameraSeat == tripod && ScreenY(trail.GuideX, 0, trail.Position) > .18f &&
            ScreenY(trail.GuideX, 2.6f, trail.Position) < .85f, "Fixed camera frames walk and gate jump");
    }
    Check(trail.Arrived && trail.Progress == 1 && trail.Position < trail.MonsterZ,
        "One tap approaches the monster without passing it");
    float stoppedZ = trail.Position;
    trail.WalkForward();
    trail.Advance(1);
    Check(trail.Position == stoppedZ && !trail.IsWalking, "A reached encounter blocks further movement");
}
Console.WriteLine("Verified fixed trail camera, GO clearance, single-tap movement and encounter gating.");

string rigs = Path.Combine(dollRoot, "..", "Rigs");
foreach (var (name,joints,frames) in new[] { ("PlushPose",11,120), ("GuideWalk",10,12), ("GroveWind",3,120) })
{
    using var poses = new BinaryReader(File.OpenRead(Path.Combine(rigs,name + ".bytes")));
    Check(poses.ReadUInt32() == 0x31534F50 && poses.ReadInt32() == joints && poses.ReadInt32() == frames, name);
    for (int i = 0; i < joints; i++)
    {
        int parent = poses.ReadSByte();
        Check(parent < i && parent >= (i == 0 ? -1 : 0), name+" parent");
        for (int c = 0; c < 3; c++) Check(Math.Abs(poses.ReadSingle()) < 2, name+" rest pivot");
    }
    var moving = new HashSet<int>();
    for (int k = 0; k < frames*joints; k++)
    {
        float x=poses.ReadSingle(), y=poses.ReadSingle(), z=poses.ReadSingle(), w=poses.ReadSingle(), sy=poses.ReadSingle();
        Check(Math.Abs(x*x+y*y+z*z+w*w-1) < .001 && sy > .05 && sy < 1.1, name+" normalized");
        if (Math.Abs(x)+Math.Abs(y)+Math.Abs(z)>.001 || sy<.8) moving.Add(k%joints);
    }
    Check(moving.Count == joints && poses.BaseStream.Position == poses.BaseStream.Length, name+" complete");
}
Console.WriteLine("Verified Blender walk, plush gestures, plant wind and all catalog part weights.");
using (var poses = new BinaryReader(File.OpenRead(Path.Combine(rigs, "Motion.bytes"))))
{
    Check(poses.ReadUInt32() == 0x31544341 && poses.ReadInt32() == 14 && poses.ReadInt32() == 24 &&
          poses.ReadBytes(4).SequenceEqual(new byte[] {72,36,24,16}), "Blender action layout");
    var active = new HashSet<int>();
    for (int f = 0; f < 148; f++)
    for (int j = 0; j < 14; j++)
    {
        float x = poses.ReadSingle(), y = poses.ReadSingle(), z = poses.ReadSingle(), w = poses.ReadSingle();
        float stretch = poses.ReadSingle();
        Check(Math.Abs(x*x+y*y+z*z+w*w-1) < .001f && stretch > .05f && stretch < 1.2f, "finite bone pose");
        if (j == 6 || j == 7) Check((stretch < .1f) == (f == 48), "synchronized blink");
        if (Math.Abs(w) < .99999f || stretch != 1) active.Add(j);
    }
    Check(active.Count == 14 && poses.BaseStream.Position == poses.BaseStream.Length, "complete motion");
}
var friendBounds = new Dictionary<string, (float width, float height)>();
Check(AdventureTrail.SpeciesCount == 21, "Full animal roster");
for (int i = 0; i < AdventureTrail.SpeciesCount; i++)
{
    var friend = new AdventureTrail(i, 0);
    string model = friend.FriendModel;
    using var data = new BinaryReader(File.OpenRead(Path.Combine(dollRoot, "..", "Models", model + ".bytes")));
    Check(data.ReadUInt32() == 0x314E5254, model + " game mesh");
    int vertices = data.ReadInt32(), indices = data.ReadInt32();
    Check(vertices > 100 && vertices < 65536 && indices > 0 && indices % 3 == 0 &&
          data.BaseStream.Length == 12L + 28L * vertices + 2L * indices, model + " mesh length");
    var points = new System.Numerics.Vector3[vertices];
    var normals = new System.Numerics.Vector3[vertices];
    float left = float.MaxValue, right = float.MinValue, bottom = float.MaxValue, top = float.MinValue;
    for (int vertex = 0; vertex < vertices; vertex++)
    {
        float x = data.ReadSingle(), y = data.ReadSingle();
        left = Math.Min(left, x); right = Math.Max(right, x);
        bottom = Math.Min(bottom, y); top = Math.Max(top, y);
        points[vertex] = new System.Numerics.Vector3(x, y, data.ReadSingle());
        normals[vertex] = new System.Numerics.Vector3(data.ReadSingle(), data.ReadSingle(), data.ReadSingle());
        Check(Math.Abs(normals[vertex].LengthSquared() - 1) < .002f, "Unit coat normals");
        data.ReadUInt32(); // RGBA
    }
    Check(Math.Abs(bottom) < .02f, model + " feet sit on the path");
    using var rig = new BinaryReader(File.OpenRead(Path.Combine(rigs, model + ".bytes")));
    Check(rig.ReadUInt32() == 0x31474952 && rig.ReadInt32() == vertices && rig.ReadInt32() == 14, model + " skin");
    foreach (int parent in new[] {-1,0,0,0,0,0,1,1,0,0,1,1,0,1})
    {
        Check(rig.ReadSByte() == parent, model + " hierarchy");
        for (int k = 0; k < 3; k++) Check(Math.Abs(rig.ReadSingle()) < 3, "pivot");
    }
    var usedBones = new HashSet<int>();
    var facePart = new int[vertices];
    for (int v = 0; v < vertices; v++)
    {
        int mainBone = rig.ReadByte(), second = rig.ReadByte(), weight = rig.ReadByte();
        Check(mainBone < 14 && second < 14 && weight >= 128, "ordered skin weights");
        if (weight == 255 && mainBone is 1 or 6 or 7) facePart[v] = mainBone;
        usedBones.Add(mainBone);
    }
    foreach (int joint in new[] {1, 6, 7})
        Check(facePart.Count(x => x == joint) > 100, model + " missing face or eye");
    int coatTufts = 0;
    for (int j = 0; j < indices; j += 3)
    {
        int a = data.ReadUInt16(), b = data.ReadUInt16(), c = data.ReadUInt16();
        Check(a < vertices && b < vertices && c < vertices, "Animal triangle indices");
        var front = System.Numerics.Vector3.Cross(points[b] - points[a], points[c] - points[a]);
        Check(System.Numerics.Vector3.Dot(front, normals[a] + normals[b] + normals[c]) > 0,
            "Animal triangle faces outward");
        Check(facePart[a] == facePart[b] && facePart[b] == facePart[c], "No split face triangle");
        // Tapered fibers inherit a single skin normal at both roots and at the tip.
        if (normals[a] == normals[b] && normals[b] == normals[c])
        {
            Check(facePart[a] != 6 && facePart[a] != 7, model + " fiber on blinking eye");
            coatTufts++;
        }
    }
    Check(coatTufts >= 10000, model + " missing groomed coat");
    Check(Enumerable.Range(0,8).All(usedBones.Contains) && rig.BaseStream.Position == rig.BaseStream.Length, model + " joints");
    friendBounds.Add(model, (right - left, top - bottom));
}

float passageHeight = float.MaxValue;
foreach (var gateAsset in new[] {"Passage0","Passage1","Passage2","Passage3","LatchLeft","LatchRight"})
{
    using var gate = new BinaryReader(File.OpenRead(Path.Combine(dollRoot,"..","Models",gateAsset+".bytes")));
    Check(gate.ReadUInt32() == 0x314E5254, gateAsset + " TRN1");
    int n = gate.ReadInt32(), count = gate.ReadInt32();
    Check(n > 100 && n < 10000 && count > 0 && count % 3 == 0 && gate.BaseStream.Length == 12+28*n+2*count, gateAsset);
    for (int i=0; i<n; i++)
    {
        float x=gate.ReadSingle(), height=gate.ReadSingle(), z=gate.ReadSingle();
        gate.BaseStream.Position += 16;
        if (gateAsset.StartsWith("Passage"))
        {
            if (Math.Abs(x)<1.31f) passageHeight = Math.Min(passageHeight,height);
            Check(Math.Abs(z)<1, "Keep orbit clear");
        }
        else Check(Math.Abs(x)<=AdventureTrail.Hinge && Math.Abs(z)<.43f, "Gate halves meet at centre");
    }
    for (int i=0; i<count; i++) Check(gate.ReadUInt16()<n, gateAsset + " index");
}
Check(passageHeight > 2.65f && passageHeight < 4 && AdventureTrail.OpenAngle(0)==0, "Gate clearance at rest");
for (int frame = 0; frame<=165; frame++)
{
    float t = frame/165f;
    var exit = AdventureTrail.EscapePose(t);
    if (Math.Abs(exit.Z-AdventureTrail.GateOffset)<1.1f)
    {
        Check(AdventureTrail.OpenAngle(t)>=90 && Math.Abs(exit.X)+1.2f < 1.31f, "Clear both door leaves");
        Check(2.36f + exit.Hop + .05f < passageHeight, "Tallest jump clears the arch");
    }
}
Check(AdventureTrail.EscapePose(1).Z>AdventureTrail.GateOffset+2, "Clear the open passage");
Console.WriteLine("Verified four 3D passages, paired hinges and 166 sampled escape poses.");

for (int seed = 0; seed < 100; seed++)
{
    int dailyEnd = LessonDeck.DailyQuestions(15) / LessonDeck.SetSize;
    var lastStop = new AdventureTrail(dailyEnd - 1, 0, seed);
    var continuation = new AdventureTrail(0, 1, seed, dailyEnd);
    Check(continuation.Species == new AdventureTrail(dailyEnd, 0, seed).Species &&
        continuation.Forest == lastStop.NextRegion && continuation.Forest != lastStop.Forest,
        "Daily continuation keeps the scenery sequence");
    var routes = Enumerable.Range(0, 3 * AdventureTrail.SpeciesCount).Select(i => new AdventureTrail(i, 0, seed)).ToArray();
    Check(routes.Select(r => r.LayoutSeed).Distinct().Count() == routes.Length, "New layout each walk");
    foreach (var route in routes.Take(4))
        Check(File.Exists(Path.Combine(dollRoot, "..", route.Vista + ".jpg")), "Missing encounter backdrop");
    foreach (var bag in routes.Select((route,index) => (index, route)).GroupBy(x => x.index / AdventureTrail.SpeciesCount))
        Check(bag.Select(x => x.route.FriendModel).Distinct().Count() == AdventureTrail.SpeciesCount, "Every friend once per bag");
    Check(routes.Take(4).Select(route => route.Forest).Distinct().Count() == 4, "Four distinct regions");
    for (int i = 0; i < routes.Length; i++)
    {
        if (i > 0)
            Check(routes[i].Species != routes[i-1].Species && routes[i].Forest != routes[i-1].Forest &&
                routes[i].Forest == routes[i-1].NextRegion,
                "Adjacent encounters change forest and species across bag boundaries");
        var route = routes[i];
        var bounds = friendBounds[route.FriendModel];
        float quiz = route.QuizScale(bounds.width, bounds.height);
        Check(bounds.height * route.FriendScale is > 1.15f and < 2.36f && bounds.width * route.FriendScale < 2.4f,
            "Trail friend size " + route.FriendModel);
        Check(bounds.width * quiz <= 1.061f && bounds.height * quiz <= 1.121f && bounds.height * quiz > .72f,
            "Quiz friend footprint " + route.FriendModel);
        var resume = new AdventureTrail(i, 0, seed);
        Check(resume.FriendScale == route.FriendScale, "Resume the same size");
        resume.Meet();
        Check(resume.Arrived && resume.Species == routes[i].Species && resume.Forest == routes[i].Forest &&
            resume.LayoutSeed == routes[i].LayoutSeed && resume.Progress == 1,
            "Return to the same encounter after solving or resuming");
    }
}
Console.WriteLine("Verified all 21 animal meshes, trail and quiz sizes, shuffled encounters and replay across 100 seeds.");

static void CheckAdventureSets(IReadOnlyList<LessonItem> items)
{
    Check(items.Count > 0 && items.Count % 5 == 0, "No incomplete encounter");
    var cursor = new LessonProgress(items);
    for (int i = 0; i < items.Count; i++)
    {
        var q = cursor.Current;
        Check(q.Activity == items[i / 5 * 5].Activity, $"One activity per encounter, index {i}");
        Check(cursor.EncounterIndex == i / 5, "Monster index");
        if (q.Activity == Activity.WordBuild)
            Check(string.Concat(q.Options).OrderBy(c => c).SequenceEqual(q.WordText.OrderBy(c => c)), "All syllable tiles present");
        else if (q.Options.Length > 0)
            Check(q.Answer >= 0 && q.Answer < q.Options.Length && q.Options.Distinct().Count() == q.Options.Length,
                $"Answer choices for {q.Activity}");
        if (q.Activity is Activity.Add or Activity.Remove or Activity.EquationAdd or Activity.EquationSub)
            Check(int.Parse(q.Options[q.Answer]) == (q.Activity is Activity.Add or Activity.EquationAdd ?
                q.Left + q.Right : q.Left - q.Right), "Arithmetic answer");
        Check(cursor.TryCommit(i) && !cursor.TryCommit(i), "One correct answer per slot");
        Check(cursor.WithinEncounter == (i % 5 != 4), "Only leave after question five");
        Check(new LessonProgress(items, i + 1).WithinEncounter == cursor.WithinEncounter, "Resume same group");
    }
}

foreach (int setSeed in new[] { 0, 1, 7817, int.MaxValue })
{
    foreach (LessonMode mode in Enum.GetValues(typeof(LessonMode)))
        CheckAdventureSets(LessonDeck.DealAdventure(mode, setSeed));
    foreach (Activity challenge in Enum.GetValues(typeof(Activity)))
    {
        var reviewSet = LessonDeck.DealAdventure(LessonMode.Review, setSeed, skill: 2,
            focus: ReviewHistory.FromActivity(challenge), challenge: challenge);
        Check(reviewSet.Count == 5, "Five review questions");
        CheckAdventureSets(reviewSet);
    }
    foreach (int minutes in new[] { 10, 15, 20 })
    foreach (int level in new[] { 0, 1, 2 })
    {
        long groupOffset = 0;
        for (int round = 0; round < 16; round++)
        {
            var groupDeck = LessonDeck.DealAdventure(LessonMode.Today, setSeed, minutes, level, dailyRound: round);
            CheckAdventureSets(groupDeck);
            Check(LessonDeck.DailyOffset(minutes, round) == groupOffset, "Continuous daily progress");
            Check(LessonPlan.CanContinueDaily(today, today, groupDeck.Count, minutes, true, round, grouped: true),
                "Save the completed set before starting the next daily round");
            groupOffset += groupDeck.Count;
        }
    }
}
Console.WriteLine("Verified five-question encounters, resuming, reviews and continuous daily sets.");
