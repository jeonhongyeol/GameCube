using System;
using System.Collections.Generic;
using System.Linq;

namespace Taltalk.Core
{
    public sealed class ListeningStory
    {
        public readonly string Title, Meaning, Art, FocusCue, Sentence, SentenceCue;
        public readonly int Scene;
        public readonly bool Alphabet;

        public (string Cue, string Subtitle) Line(int beat)
        {
            if (beat == 0)
            {
                if (Alphabet) return ("StoryLetter", "Which letter is hiding?");
                if (Scene % 3 == 0) return ("StoryLook", "What's that over there?");
                if (Scene % 3 == 1) return ("StoryGuess", "Can you guess what it is?");
                return ("StoryListen", "Listen carefully!");
            }
            if (beat == 2) return (SentenceCue, Sentence);
            return (FocusCue, Title);
        }

        internal ListeningStory(char letter)
        {
            Title = letter.ToString() + char.ToLowerInvariant(letter);
            Meaning = "알파벳";
            Alphabet = true;
            FocusCue = "EnglishLetter" + letter;
            Scene = (letter - 'A') % 6;
            Sentence = "Can you say it with me?";
            SentenceCue = "StoryTogether";
        }

        internal ListeningStory(string word, string sentence, int scene, bool second)
        {
            var card = EnglishLessons.Vocabulary.Single(v => v.Word == word);
            Title = word;
            Meaning = card.Meaning;
            Art = card.Art;
            FocusCue = card.Cue;
            Scene = scene;
            Sentence = sentence;
            SentenceCue = (second ? "StoryPlay" : "StoryFind") + word;
        }
    }

    public static class ListeningStories
    {
        // Also used verbatim by the offline speech builder: subtitles and narration share one script.
        private static readonly (string Word, string Find, string Play)[] Scripts =
        {
            ("apple", "An apple fell from the tree.", "Let's share this crunchy apple!"),
            ("train", "Here comes the train!", "The train goes through a tunnel."),
            ("fox", "A fox is hiding in the grass.", "The fox waves its fluffy tail."),
            ("pear", "I found a pear in my basket.", "Cut the pear in half, please."),
            ("panda", "The panda is eating bamboo.", "A sleepy panda rolls over."),
            ("rocket", "The rocket is ready!", "Three, two, one! Up goes the rocket!"),
            ("butterfly", "A butterfly lands on my nose.", "Can you fly like a butterfly?"),
            ("strawberry", "Look at that red strawberry!", "I put a strawberry on my cake."),
            ("bag", "My bag is full of toys.", "What is inside your bag?"),
            ("scissors", "I need scissors for my paper.", "Please pass the scissors."),
            ("tree", "A bird lives in this tree.", "Let's rest under the tree."),
            ("leaf", "A leaf floats down.", "The wind blows the leaf away."),
            ("banana", "A banana is in my lunch box.", "Let's peel the banana."),
            ("sea", "I can hear the sea.", "The sun sets over the sea."),
            ("squirrel", "A squirrel found a nut.", "The squirrel runs up the tree."),
            ("ladder", "The ladder is very tall.", "Dad holds the ladder for me."),
            ("radio", "The radio is playing music.", "Let's dance to the radio!"),
            ("camera", "I found my camera.", "Smile for the camera!"),
            ("gorilla", "The gorilla has long arms.", "A gorilla beats its chest."),
            ("koala", "A koala hugs a tree.", "The baby koala takes a nap."),
            ("garlic", "I can smell garlic.", "Let's add garlic to our soup."),
            ("hippo", "I see a hippo in the pond.", "The hippo opens its mouth wide."),
            ("pants", "Where are my pants?", "These pants have big pockets."),
            ("basket", "The basket is empty.", "Put the fruit in the basket."),
            ("lion", "A lion has a big mane.", "Can you roar like a lion?"),
            ("deer", "A deer peeks out.", "The deer jumps over a log."),
            ("candy", "I found a piece of candy.", "This candy tastes sweet."),
            ("doctor", "The doctor is here.", "The doctor listens to my heart."),
            ("baby", "The baby is smiling.", "Shh, the baby is asleep."),
            ("piano", "I hear a piano.", "Let's play the piano together."),
            ("hat", "My hat blew away!", "The hat fits you perfectly."),
            ("chair", "There is a chair by the window.", "Please sit on this chair."),
            ("pizza", "Our pizza is hot.", "Would you like some pizza?"),
            ("potato", "A potato grows underground.", "Let's mash the potato."),
            ("box", "The box is shaking!", "Open the box and look inside."),
            ("bike", "My bike has two wheels.", "I wear a helmet on my bike."),
            ("car", "The car stops at the light.", "Let's wash the car."),
            ("lock", "There is a lock on the gate.", "This key opens the lock."),
            ("guitar", "I hear a guitar.", "Can you play the guitar?"),
            ("camel", "A camel walks on the sand.", "The camel has a hump."),
            ("sofa", "My teddy is on the sofa.", "Let's read on the sofa."),
            ("onion", "An onion has many layers.", "This onion makes me cry."),
            ("heart", "I drew a heart for you.", "My heart goes boom, boom!"),
            ("spider", "A spider spins a web.", "Count the legs on the spider."),
            ("mirror", "I see myself in the mirror.", "Make a funny face in the mirror!"),
            ("turtle", "The turtle carries its shell.", "The turtle swims away."),
            ("muffin", "The muffin smells good.", "I baked a muffin for you."),
            ("bus", "The bus is coming.", "Let's ride the bus to school."),
            ("gift", "I have a gift for you.", "Let's unwrap the gift!"),
            ("whale", "A whale comes up for air.", "The whale splashes its tail."),
            ("cat", "A cat is under the bed.", "The cat chases a ball."),
            ("donut", "This donut has a hole.", "I like sprinkles on my donut."),
            ("robot", "The robot says hello.", "Let's move like a robot!"),
            ("boat", "A boat floats on the lake.", "Row the boat with me."),
            ("duck", "A duck swims by.", "Can you waddle like a duck?"),
            ("orange", "An orange is round.", "I made fresh orange juice."),
            ("elephant", "An elephant has big ears.", "The elephant sprays water."),
            ("rabbit", "A rabbit is in the garden.", "Hop like a rabbit!"),
            ("tomato", "The tomato is ripe.", "Let's pick a tomato."),
            ("grapes", "I see a bunch of grapes.", "Let's wash the grapes."),
            ("fork", "My fork is next to my plate.", "I eat pasta with a fork."),
            ("pumpkin", "What a big pumpkin!", "Let's make pumpkin soup."),
            ("tiger", "A tiger has stripes.", "The tiger walks very quietly."),
            ("cloud", "That cloud looks like a sheep.", "The cloud hides the sun."),
            ("rainbow", "A rainbow appears after the rain.", "Can you count the colors in the rainbow?"),
            ("owl", "An owl wakes up at night.", "The owl says hoo, hoo!"),
            ("towel", "My towel is soft.", "Dry your hands with a towel."),
            ("umbrella", "I hear rain on my umbrella.", "Come under my umbrella."),
            ("milk", "There is milk in my cup.", "Pour some milk, please."),
            ("juice", "My juice is cold.", "Would you like some juice?"),
            ("cookie", "I see a cookie in the jar.", "Let's split the cookie."),
            ("giraffe", "A giraffe has a long neck.", "The giraffe reaches the leaves."),
            ("penguin", "A penguin stands on the ice.", "Slide like a penguin!"),
            ("octopus", "An octopus has eight arms.", "The octopus hides behind a rock."),
            ("bee", "A bee visits a flower.", "Buzz like a bee!"),
            ("puppy", "The puppy wants to play.", "The puppy brings the ball back."),
            ("chick", "A chick comes out of an egg.", "The chick follows its mother."),
            ("monkey", "A monkey hangs from a branch.", "The monkey swings away."),
            ("snail", "A snail leaves a shiny trail.", "The snail moves so slowly."),
            ("fish", "A fish blows bubbles.", "The fish swims in a circle."),
            ("parrot", "The parrot says my name.", "Say hello to the parrot."),
            ("mango", "The mango smells sweet.", "Let's slice the mango."),
            ("cherry", "A cherry is on top.", "I picked a cherry for you."),
            ("lemon", "The lemon is yellow.", "Wow, this lemon is sour!"),
            ("peach", "A peach feels fuzzy.", "This peach is so juicy."),
            ("corn", "The corn is growing tall.", "I like butter on my corn."),
            ("carrot", "I see a carrot in the soil.", "Pull the carrot out!"),
            ("bread", "The bread is still warm.", "Let's put jam on the bread."),
            ("cake", "The cake has three candles.", "Let's cut the birthday cake."),
            ("plane", "A plane is in the sky.", "The plane lands safely."),
            ("taxi", "Our taxi is here.", "Let's take a taxi home."),
            ("balloon", "My balloon floats up.", "Hold the balloon tightly!"),
            ("crown", "I found a shiny crown.", "Try on this crown."),
            ("clock", "The clock goes tick, tock.", "Look at the clock. It's noon!"),
            ("key", "I found a tiny key.", "Turn the key in the door."),
            ("pencil", "My pencil is sharp.", "Draw a star with your pencil."),
            ("bed", "My bed is cozy.", "Time to get ready for bed."),
            ("soap", "The soap makes bubbles.", "Wash your hands with soap."),
            ("plate", "There is a plate on the table.", "Put the toast on your plate."),
            ("spoon", "I found my little spoon.", "Stir the soup with a spoon."),
            ("drum", "I hear a loud drum.", "Tap the drum three times."),
            ("tent", "Our tent is by the river.", "Let's sleep in the tent."),
            ("snowman", "The snowman has a carrot nose.", "Give the snowman a scarf."),
            ("rose", "A rose is blooming.", "Smell this lovely rose."),
            ("sun", "The sun is rising.", "The sun feels warm."),
            ("moon", "The moon is bright tonight.", "Wave good night to the moon."),
            ("earth", "Earth is our home.", "Let's take care of Earth."),
            ("eraser", "Where is my eraser?", "This eraser removes pencil marks.")
        };

        public static readonly IReadOnlyList<ListeningStory> All = Array.AsReadOnly(
            Enumerable.Range(0, 26).Select(i => new ListeningStory((char)('A' + i)))
                .Concat(Scripts.Select((s, i) => new ListeningStory(s.Word, s.Find, i % 6, false)))
                .Concat(Scripts.Select((s, i) => new ListeningStory(s.Word, s.Play, (i + 3) % 6, true))).ToArray());
    }
}
