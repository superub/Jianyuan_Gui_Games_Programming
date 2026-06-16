public interface IStatueRespawnable
{
    bool CanRespawnAtStatue { get; }
    void DespawnForStatueRespawn();
    void RespawnFromStatue();
}
