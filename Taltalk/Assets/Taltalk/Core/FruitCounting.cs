using System;
using System.Collections.Generic;

namespace Taltalk.Core
{
    public enum FruitKind { Apple, Pear, Strawberry }
    public enum CountAnswer { Ignored, Retry, Correct }

    public sealed class FruitQuestion
    {
        public FruitKind Fruit { get; }
        public int Quantity { get; }
        public IReadOnlyList<int> Choices { get; }

        internal FruitQuestion(FruitKind fruit, int quantity, params int[] choices)
        {
            Fruit = fruit;
            Quantity = quantity;
            Choices = Array.AsReadOnly(choices);
        }

        public static IReadOnlyList<FruitQuestion> Starter { get; } = Array.AsReadOnly(new[]
        {
            new FruitQuestion(FruitKind.Apple, 3, 2, 3, 4),
            new FruitQuestion(FruitKind.Pear, 2, 3, 1, 2),
            new FruitQuestion(FruitKind.Strawberry, 4, 4, 5, 3),
            new FruitQuestion(FruitKind.Apple, 1, 2, 1, 3),
            new FruitQuestion(FruitKind.Pear, 5, 5, 3, 4)
        });
    }

    public sealed class FruitCountingRound
    {
        private readonly int[] order;
        public FruitQuestion Question { get; }
        public int Counted { get; private set; }
        public bool IsComplete { get; private set; }

        public FruitCountingRound(FruitQuestion question)
        {
            Question = question ?? throw new ArgumentNullException(nameof(question));
            order = new int[question.Quantity];
        }

        public bool TryCount(int index, out int ordinal)
        {
            ordinal = 0;
            if (IsComplete || index < 0 || index >= order.Length) return false;
            ordinal = order[index];
            if (ordinal != 0) return false;
            ordinal = order[index] = ++Counted;
            return true;
        }

        public bool ResetCount()
        {
            if (IsComplete) return false;
            Array.Clear(order, 0, order.Length);
            Counted = 0;
            return true;
        }

        public CountAnswer Answer(int number)
        {
            if (IsComplete) return CountAnswer.Ignored;
            foreach (int choice in Question.Choices)
            {
                if (number != choice) continue;
                if (number != Question.Quantity) return CountAnswer.Retry;
                IsComplete = true;
                return CountAnswer.Correct;
            }
            return CountAnswer.Ignored;
        }
    }
}
