using System;
using Messenger.Services.MessageProcessorService;

var cases = new (bool Enabled, string Words, string Message, bool Expect)[]
{
    (false, "Mango", "Mango", false),
    (false, "Mango", "Mango1", false),
    (true, "Mango", "Mango", true),
    (true, "Mango", "Mango1", true),
    (true, "Mango", "Mango2", true),
    (true, "Mango", "Mango3", true),
    (true, "Mango", "Mango4", true),
    (true, "Mango", "Mango5", true),
    (true, "Mango", "Mango0", true),
    (true, "Mango", "Mango00", false),
    (true, "Mango", "mango0", false),
    (true, "Mango", "Mango0 hi!", false),
    (true, "Mango0", "Mango0", false),
    (true, "Mango, Door_2a", "Door_2a0", true),
    (true, "Mango", "Mango6", false),
    (true, "Mango", "Mango11", false),
    (true, "Mango", "mango", false),
    (true, "Mango", "Mango ", false),
    (true, "Mango", "Mango hi!", false),
    (true, "Mango", "hi Mango", false),
    (true, "Mango", "Mango\n", false),
    (true, " Mango, , Door_2a  ,", "Door_2a4", true),
    (true, " Mango, , Door_2a  ,", "Mango2", true),
    (true, "^Mango$,.*", "Mango", false),
    (true, "A1", "A1", false),
    (true, "A-b", "A-b3", true),
    (true, null, "Mango", false),
    (true, "Mango", null, false),
    (true, new string('A', 49), new string('A', 49), false)
};

foreach(var test in cases)
{
    var actual = QuietTellFilter.Matches(test.Enabled, test.Words, test.Message);
    if(actual != test.Expect) throw new Exception($"Unexpected result for {test}: {actual}");
}

var policies = new (bool Enabled, bool Hide, string Message, QuietTellFilter.Handling Expect)[]
{
    (true, false, "Mango", QuietTellFilter.Handling.Quiet),
    (true, false, "Mango0", QuietTellFilter.Handling.Quiet),
    (true, true, "Mango0", QuietTellFilter.Handling.Hidden),
    (false, true, "Mango0", QuietTellFilter.Handling.Normal),
    (true, true, "Mango", QuietTellFilter.Handling.Hidden),
    (true, true, "Mango5", QuietTellFilter.Handling.Hidden),
    (true, true, "Hey Mango", QuietTellFilter.Handling.Normal),
    (true, true, "Mango2", QuietTellFilter.Handling.Hidden),
    (false, true, "Mango", QuietTellFilter.Handling.Normal)
};

foreach(var test in policies)
{
    var actual = QuietTellFilter.Classify(test.Enabled, test.Hide, "Mango", test.Message);
    if(actual != test.Expect) throw new Exception($"Unexpected policy for {test}: {actual}");
}

Console.WriteLine($"{cases.Length + policies.Length} quiet-tell checks passed.");

XimImportTests.Run();
XimHistoryTests.Run();
