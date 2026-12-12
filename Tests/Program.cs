using System;
using Messenger.Services.MessageProcessorService;

var cases = new (bool Enabled, bool Incoming, string Words, string Message, bool Expect)[]
{
    (false, true, "Mango", "Mango", false),
    (true, false, "Mango", "Mango", false),
    (true, true, "Mango", "Mango", true),
    (true, true, "Mango", "Mango1", true),
    (true, true, "Mango", "Mango2", true),
    (true, true, "Mango", "Mango3", true),
    (true, true, "Mango", "Mango4", true),
    (true, true, "Mango", "Mango5", true),
    (true, true, "Mango", "Mango0", false),
    (true, true, "Mango", "Mango6", false),
    (true, true, "Mango", "Mango11", false),
    (true, true, "Mango", "mango", false),
    (true, true, "Mango", "Mango ", false),
    (true, true, "Mango", "Mango hi!", false),
    (true, true, "Mango", "hi Mango", false),
    (true, true, "Mango", "Mango\n", false),
    (true, true, " Mango, , Door_2a  ,", "Door_2a4", true),
    (true, true, " Mango, , Door_2a  ,", "Mango2", true),
    (true, true, "^Mango$,.*", "Mango", false),
    (true, true, "A1", "A1", false),
    (true, true, "A-b", "A-b3", true),
    (true, true, null, "Mango", false),
    (true, true, "Mango", null, false),
    (true, true, new string('A', 49), new string('A', 49), false)
};

foreach(var test in cases)
{
    var actual = QuietTellFilter.Matches(test.Enabled, test.Incoming, test.Words, test.Message);
    if(actual != test.Expect) throw new Exception($"Unexpected result for {test}: {actual}");
}

var policies = new (bool Enabled, bool Hide, bool Incoming, string Message, QuietTellFilter.Handling Expect)[]
{
    (true, false, true, "Mango", QuietTellFilter.Handling.Quiet),
    (true, true, true, "Mango", QuietTellFilter.Handling.Hidden),
    (true, true, true, "Mango5", QuietTellFilter.Handling.Hidden),
    (true, true, true, "Hey Mango", QuietTellFilter.Handling.Normal),
    (true, true, false, "Mango", QuietTellFilter.Handling.Normal),
    (false, true, true, "Mango", QuietTellFilter.Handling.Normal)
};

foreach(var test in policies)
{
    var actual = QuietTellFilter.Classify(test.Enabled, test.Hide, test.Incoming, "Mango", test.Message);
    if(actual != test.Expect) throw new Exception($"Unexpected policy for {test}: {actual}");
}

Console.WriteLine($"{cases.Length + policies.Length} quiet-tell checks passed.");

XimImportTests.Run();
XimHistoryTests.Run();
