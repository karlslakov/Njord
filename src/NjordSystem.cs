namespace Njord
{
    public abstract class NjordSystem
    {
        public virtual void SetupGame(NjordGame game) { }
        public virtual void Start(NjordGame game) { }
        public virtual void RoundStart(NjordGame game) { }
        public virtual void RoundEnd(NjordGame game) { }
        public virtual void Tick(NjordGame game) { }
        public virtual void OnDirty(NjordGame game) { }
    }
    
}
