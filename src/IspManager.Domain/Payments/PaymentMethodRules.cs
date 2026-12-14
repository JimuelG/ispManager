namespace IspManager.Domain.Payments;
public static class PaymentMethodRules
{
    public static bool RequiresReferenceNumber(this PaymentMethod method) => method != PaymentMethod.Cash;
    public static bool IsVerifiedWhenRecorded(this PaymentMethod method) => method == PaymentMethod.Cash;
}