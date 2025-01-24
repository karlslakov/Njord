using Unicorn;

namespace Njord
{
    public struct NjordSettings : ISerializable
    {
        public int MaxEntities;
        public Fix64 DeltaTime;
        public Fix64 PreGamePauseDuration;
        public Fix64 BiddingTimeMax;
        public Fix64 BiddingTimeMin;
        public Fix64 BiddingTimeDeltaPerBid;
        public Fix64 FactionSelectTime;
        public Fix64 RoundTime;
        public int NumPlayers;

        public void Serialize(ISerializer serializer)
        {
            serializer.Serialize(ref MaxEntities);
            serializer.Serialize(ref DeltaTime);
            serializer.Serialize(ref PreGamePauseDuration);
            serializer.Serialize(ref BiddingTimeMax);
            serializer.Serialize(ref BiddingTimeMin);
            serializer.Serialize(ref BiddingTimeDeltaPerBid);
            serializer.Serialize(ref FactionSelectTime);
            serializer.Serialize(ref RoundTime);
            serializer.Serialize(ref NumPlayers);
        }
    }
}
