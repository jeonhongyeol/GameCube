using Taltalk.Core;

static void Check(bool condition, string note)
{
    if (!condition) throw new InvalidOperationException(note);
}

int strokes = 0;
int[] sizes = {14,10,6,21};
for (int category=0; category<sizes.Length; category++)
{
    Check(GlyphCatalog.For(category).Count==sizes[category],"Catalog full range");
    foreach (var glyph in GlyphCatalog.For(category))
    {
        var attempt = new PracticeSession(glyph);
        for (int cell=0; cell<glyph.Cells.Length; cell++)
        {
            foreach (var guide in glyph.Cells[cell])
            {
                Check(attempt.Submit(cell,guide)==StrokeResult.Accepted, $"Valid guide for {glyph.Name}, cell {cell}, stroke {attempt.Stroke}");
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
var zero=GlyphCatalog.For(3)[0].Cells[0][0];
Check(StrokeJudge.Evaluate(zero,new[]{zero[0],zero[0]})==StrokeResult.End,"Reject stationary closed loop");
Check(StrokeJudge.Evaluate(zero,zero.Reverse().ToArray())!=StrokeResult.Accepted,"Reject reversed closed loop");
var vowel = new PracticeSession(GlyphCatalog.For(1)[0]);
Check(vowel.Submit(0,vowel.CurrentCell[1])==StrokeResult.Start && vowel.Stroke==0,"Reject second stroke first");
Check(vowel.Submit(0,vowel.CurrentCell[0])==StrokeResult.Accepted && vowel.Stroke==1,"Advance one stroke");
Check(vowel.Submit(0,vowel.CurrentCell[0])!=StrokeResult.Accepted && vowel.Stroke==1,"Retain the approved stroke on failure");
var resumed = new PracticeSession(vowel.Glyph, vowel.Cell, vowel.Stroke);
Check(resumed.Submit(0,resumed.CurrentCell[1])==StrokeResult.Accepted && resumed.IsComplete,"Resume current stroke");
var twelve = new PracticeSession(GlyphCatalog.For(3)[12]);
Check(twelve.Submit(1,twelve.Glyph.Cells[1][0])==StrokeResult.Start,"Require the tens cell first");
Check(twelve.Submit(0,twelve.CurrentCell[0])==StrokeResult.Accepted && twelve.Cell==1,"Move to ones cell");
Console.WriteLine($"Verified {strokes} reference strokes plus order, direction, early release, closed loops, retries and place order.");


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
var expectedWords = new[] { "나비", "사과", "기차" };
Check(hangul.Where(item => item.Activity == Activity.Word).Select(item => item.Prefix + item.Options[item.Answer])
    .SequenceEqual(expectedWords), "Build the three picture words");
foreach (var exercise in hangul.Where(item => item.Activity == Activity.Word || item.Activity == Activity.Listen))
    Check(exercise.Answer < exercise.Options.Length && exercise.Options.Distinct().Count() == exercise.Options.Length,
        "One Hangul tile matches the prompt");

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
    bool greater = exercise.Activity is Activity.More or Activity.Larger;
    int marked = exercise.Answer == 0 ? exercise.Left : exercise.Right;
    int other = exercise.Answer == 0 ? exercise.Right : exercise.Left;
    Check(greater ? marked > other : marked < other, "Correct comparison side");
}

var dailySizes = new Dictionary<int, int> { [10] = 6, [15] = 10, [20] = 18 };
var dailyMath = new[] { Activity.Count, Activity.Add, Activity.More };
foreach (var preset in dailySizes)
{
    for (int skill = 0; skill < dailyMath.Length; skill++)
    {
        var daily = LessonPlan.Build(LessonMode.Today, preset.Key, skill);
        Check(daily.Count == preset.Value && daily[0].Activity == Activity.Listen && daily[^1].Activity == Activity.Trace,
            "Daily preset keeps the study order");
        Check(daily.Any(item => item.Activity == dailyMath[skill]), "Daily math follows unlocked skills");
    }
}
var items = LessonPlan.Build(LessonMode.Today);
var cursor = new LessonProgress(items);
Check(!cursor.TryCommit(1) && !cursor.SaveStroke(0, 1), "Ignore stale callbacks and strokes on other activities");
Check(cursor.TryCommit(0) && !cursor.TryCommit(0), "Commit each prompt once");
int traceIndex = Array.FindIndex(items.ToArray(), item => item.Activity == Activity.Trace &&
    item.Glyph.Cells[0].Length > 1);
Check(traceIndex > 0, "Daily practice has a multi-stroke guide");
var beforeRestart = new LessonProgress(items, traceIndex);
Check(beforeRestart.SaveStroke(0, 1) && !beforeRestart.SaveStroke(0, 0) && !beforeRestart.SaveStroke(99, 1),
    "Persist only valid forward progress");
var afterRestart = new LessonProgress(items, beforeRestart.Index, beforeRestart.Cell, beforeRestart.Stroke);
Check(afterRestart.Index == traceIndex && afterRestart.Stroke == 1, "Restore the latest approved stroke");
afterRestart.ResetCurrentStroke();
Check(afterRestart.Stroke == 0 && afterRestart.Index == traceIndex, "Reset just the current glyph");
while (!afterRestart.Finished)
    Check(afterRestart.TryCommit(afterRestart.Index), "Continue from the saved item through completion");
Check(new LessonProgress(items, afterRestart.Index).Finished && !afterRestart.TryCommit(afterRestart.Index),
    "Completion restores cleanly and commits only once");
Console.WriteLine("Verified nine daily plans, Hangul words, counting 0–20, transfers, comparison order and lesson checkpoints.");
