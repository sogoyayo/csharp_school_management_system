using SchoolMs.Domain;

namespace SchoolMs;

/// <summary>
/// The preset course catalogue.
/// </summary>
/// <remarks>
/// Built once as static readonly arrays and shared by every school, so no
/// school pays to rebuild fifty questions. Each school still gets its own
/// <see cref="Course"/> objects — and so its own grading scale and its own
/// assigned teacher.
/// </remarks>
public static class Seed
{
    private static readonly Question[] Rust =
    [
        Questions.MultipleChoice(
            "Which keyword makes a binding mutable?", ["let", "mut", "var", "const"], 1),
        Questions.TrueFalse(
            "A value may have two mutable references alive at the same time.", false),
        Questions.MultipleChoice(
            "Which type owns its heap-allocated text?", ["&str", "String", "char", "str"], 1),
        Questions.TrueFalse("Rust manages memory with a garbage collector.", false),
        Questions.FillInGap("The keyword that attaches methods to a type is ___", "impl"),
        Questions.MultipleChoice(
            "Which macro prints a line to standard output?",
            ["print!", "println!", "format!", "write!"],
            1),
        Questions.TrueFalse("The Option type has exactly two variants, Some and None.", true),
        Questions.FillInGap(
            "The Cargo subcommand that runs a project's tests is `cargo ___`", "test"),
        Questions.MultipleChoice(
            "What is the default integer type for an unannotated whole number?",
            ["i32", "u32", "i64", "usize"],
            0),
        Questions.FillInGap(
            "The enum used for recoverable errors, holding Ok and Err, is ___", "Result"),
    ];

    private static readonly Question[] Solidity =
    [
        Questions.MultipleChoice(
            "Which modifier marks a function that reads state but never modifies it?",
            ["pure", "view", "payable", "external"],
            1),
        Questions.TrueFalse("Solidity is a statically typed language.", true),
        Questions.FillInGap("The smallest denomination of ether is called a ___", "wei"),
        Questions.MultipleChoice(
            "Which type holds an Ethereum account identifier?",
            ["bytes32", "address", "uint256", "string"],
            1),
        Questions.TrueFalse("A constructor runs once at deployment, not on every call.", true),
        Questions.FillInGap("The keyword that defines a custom grouped data type is ___", "struct"),
        Questions.MultipleChoice(
            "Which visibility allows calls only from inside the same contract?",
            ["public", "private", "external", "internal"],
            1),
        Questions.TrueFalse("A mapping can be iterated over directly in Solidity.", false),
        Questions.FillInGap(
            "The statement that reverts a transaction when a condition fails is ___", "require"),
        Questions.MultipleChoice(
            "Which global holds the address that called the current function?",
            ["msg.sender", "tx.origin", "block.coinbase", "address(this)"],
            0),
    ];

    private static readonly Question[] Web3 =
    [
        Questions.MultipleChoice(
            "Which field in a block links it to the one before it?",
            ["nonce", "previous hash", "merkle root", "timestamp"],
            1),
        Questions.TrueFalse("Anyone can read the ledger of a public blockchain.", true),
        Questions.FillInGap(
            "A program that runs on a blockchain is called a smart ___",
            "contract",
            "smart contract"),
        Questions.MultipleChoice(
            "Which consensus mechanism requires validators to lock up tokens?",
            ["proof of work", "proof of stake", "proof of authority", "proof of burn"],
            1),
        Questions.TrueFalse(
            "You should paste your private key into a dApp to connect your wallet.", false),
        Questions.FillInGap(
            "A token whose units are each unique rather than interchangeable is an ___",
            "NFT",
            "non-fungible token"),
        Questions.MultipleChoice(
            "Which of these can be shared publicly to receive funds?",
            ["seed phrase", "wallet address", "private key", "keystore password"],
            1),
        Questions.TrueFalse("A confirmed transaction can be edited later by its sender.", false),
        Questions.FillInGap(
            "A batch of transactions committed to the chain together is called a ___", "block"),
        Questions.MultipleChoice(
            "Which is a Layer 2 scaling approach?",
            ["rollups", "mining", "hashing", "airdrops"],
            0),
    ];

    private static readonly Question[] Prompt =
    [
        Questions.MultipleChoice(
            "What is it called when a prompt includes worked examples?",
            ["zero-shot", "few-shot", "fine-tuning", "pre-training"],
            1),
        Questions.TrueFalse(
            "Asking a model to reason step by step is called chain-of-thought prompting.", true),
        Questions.FillInGap("A prompt that supplies no examples at all is called ___-shot", "zero"),
        Questions.MultipleChoice(
            "Which part of a prompt sets the model's persona and standing rules?",
            ["system prompt", "temperature", "token limit", "stop sequence"],
            0),
        Questions.TrueFalse(
            "Raising the temperature generally makes output more deterministic.", false),
        Questions.FillInGap("The unit a language model measures text in is the ___", "token"),
        Questions.MultipleChoice(
            "What limits how much text a model can consider at once?",
            ["context window", "vocabulary", "batch size", "learning rate"],
            0),
        Questions.TrueFalse(
            "Specifying an output format in the prompt makes parsing the reply easier.", true),
        Questions.FillInGap(
            "When a model states something false with confidence, it is called a ___",
            "hallucination"),
        Questions.MultipleChoice(
            "Which setting change makes output more reproducible?",
            ["higher temperature", "lower temperature", "a longer prompt", "more examples"],
            1),
    ];

    private static readonly Question[] Web2 =
    [
        Questions.MultipleChoice(
            "Which HTTP method conventionally creates a new resource?",
            ["GET", "POST", "HEAD", "OPTIONS"],
            1),
        Questions.TrueFalse("HTTP 404 means the server refuses to authorise the request.", false),
        Questions.FillInGap(
            "The scheme that carries HTTP over an encrypted connection is ___", "https"),
        Questions.MultipleChoice(
            "Which status code family indicates a client error?", ["2xx", "3xx", "4xx", "5xx"], 2),
        Questions.TrueFalse(
            "Cookies are stored by the browser and sent back on later requests.", true),
        Questions.FillInGap(
            "The API style built around resources and HTTP verbs is called ___", "REST", "RESTful"),
        Questions.MultipleChoice(
            "What does DNS resolve a domain name into?",
            ["an IP address", "a MAC address", "a port number", "a certificate"],
            0),
        Questions.TrueFalse("JSON is a language-independent data interchange format.", true),
        Questions.FillInGap(
            "The part of a URL after the question mark is called the query ___",
            "string",
            "parameters"),
        Questions.MultipleChoice(
            "Which browser storage is discarded when the tab is closed?",
            ["sessionStorage", "localStorage", "IndexedDB", "cookies"],
            0),
    ];

    private static readonly (string Code, string Title, Question[] Questions)[] CatalogueEntries =
    [
        ("RUST", "Rust Programming", Rust),
        ("SOLIDITY", "Solidity & Smart Contracts", Solidity),
        ("WEB3", "Web3 Fundamentals", Web3),
        ("PROMPT", "Prompt Engineering", Prompt),
        ("WEB2", "Web2 Foundations", Web2),
    ];

    /// <summary>The five courses every new school starts with.</summary>
    public static IReadOnlyList<Course> Catalogue() => CatalogueEntries
        .Select(entry => new Course(CourseCode.Parse(entry.Code), entry.Title, entry.Questions))
        .ToList();
}
