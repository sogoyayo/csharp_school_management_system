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
}
