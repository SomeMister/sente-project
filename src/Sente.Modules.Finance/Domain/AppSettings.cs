namespace Sente.Modules.Finance.Domain;

public class AppSettings
{
    public Guid Id { get; private set; }
    public decimal CreditLimit { get; private set; }

    private AppSettings() { }

    public static AppSettings Create(decimal creditLimit) =>
        new() { Id = Guid.NewGuid(), CreditLimit = creditLimit };

    public void UpdateCreditLimit(decimal newLimit)
    {
        if (newLimit < 0)
            throw new ArgumentException("Credit limit cannot be negative.", nameof(newLimit));
        CreditLimit = newLimit;
    }
}
