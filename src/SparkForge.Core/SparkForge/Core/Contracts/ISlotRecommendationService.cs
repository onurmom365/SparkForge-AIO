namespace SparkForge.Core.Contracts;

public interface ISlotRecommendationService
{
    SlotRecommendationResult Recommend(JsonReferenceIndexSnapshot? index, SlotRecommendationRequest request);
}
