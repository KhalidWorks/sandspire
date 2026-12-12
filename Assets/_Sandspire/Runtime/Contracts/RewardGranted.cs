using Sandspire.Foundation;
namespace Sandspire.Contracts
{
    public readonly struct RewardGranted
    {
        public readonly OperationId OperationId;
        public readonly TransactionId TransactionId;
        public readonly RewardKey RewardKey;
        public readonly RewardKind Reward;
        public readonly int Amount;
        public RewardGranted(OperationId op, TransactionId tx, RewardKey key, (RewardKind Kind, int Amount) grant)
            => (OperationId, TransactionId, RewardKey, Reward, Amount) = (op, tx, key, grant.Kind, grant.Amount);
    }
}
