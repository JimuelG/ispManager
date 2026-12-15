using System.Globalization;
using IspManager.Domain.Common;

namespace IspManager.Domain.Numbering;

public class DocumentCounter : AuditableEntity, IAggregateRoot
{
	public const int PrefixMaxLength = 10;
	public const int MaxDigits = 12;

	private DocumentCounter()
	{
	}

	public DocumentType Type { get; private set; }

	public string Prefix { get; private set; } = null!;
	public int Padding { get; private set; }
	public long NextNumber { get; private set; }
	public long IssuedCount { get; private set; }

	public static DocumentCounter Create(DocumentType type, string prefix, int padding, long firstNumber = 1)
	{
		if (!Enum.IsDefined(type))
		{
			throw new DomainException("Unknown document type");
		}

		return new DocumentCounter
		{
			Type = type,
			Prefix = Guard.NotBlank(prefix, "Prefix", PrefixMaxLength),
			Padding = Guard.InRange(padding, 1, MaxDigits, "Number of digits"),
			NextNumber = Guard.AtLeast(firstNumber, 1L, "Next number"),
		};
	}

	public static IReadOnlyList<DocumentCounter> CreateDefaults() =>
	[
		Create(DocumentType.AccountNumber, "ACC-", 6),
		Create(DocumentType.Invoice, "INV-", 7),
		Create(DocumentType.OfficialReceipt, "OR-", 7),
		Create(DocumentType.JobOrder, "JO-", 6),
	];

	public string Preview() => Format(NextNumber);

	public string Issue()
	{
		var number = Format(NextNumber);

		NextNumber++;
		IssuedCount++;

		return number;
	}

	public void Configure(string prefix, long nextNumber)
	{
		if (IssuedCount > 0)
		{
			throw new DomainException($"The {DisplayName(Type)} numbering can no longer be changed because numbers have already been issued.");
		}

		var newPrefix = Guard.NotBlank(prefix, "Prefix", PrefixMaxLength);
		var newNextNumber = Guard.AtLeast(nextNumber, 1L, "Next number");

		Prefix = newPrefix;
		NextNumber = newNextNumber;
	}

	private string Format(long number) =>
		Prefix + number.ToString(CultureInfo.InvariantCulture).PadLeft(Padding, '0');

	private static string DisplayName(DocumentType type) => type switch
	{
		DocumentType.AccountNumber => "account number",
		DocumentType.Invoice => "invoice",
		DocumentType.OfficialReceipt => "official receipt",
		DocumentType.JobOrder => "job order",
		_ => type.ToString(),
	};
}