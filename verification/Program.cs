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
