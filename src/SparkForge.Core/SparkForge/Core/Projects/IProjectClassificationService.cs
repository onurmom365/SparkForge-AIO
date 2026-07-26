namespace SparkForge.Core.Projects;

public interface IProjectClassificationService
{
    ProjectClassification Classify(string jsonPath);
}
