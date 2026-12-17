using System.Collections.Generic;
using System.Linq;

public static class AHPPowerMethod
{
    //This class calculates the weights of indicators within a specific dimension using the Analytic Hierarchy Process (AHP) and the Power Method for eigenvector calculation.
    //The AHP is a structured technique for organizing and analyzing complex decisions, based on mathematics and psychology.
    //It allows decision-makers to model a complex problem in a hierarchical structure showing the relationships of the goal, criteria (dimensions), sub-criteria, and alternatives (indicators).
    //In particular, in this case, we are using the power method to calculate the principal eigenvector of a pairwise comparison matrix, which represents the relative weights of indicators within a specific dimension.

    //Here is a breakdown of what exactly this script does:
    //1. It takes a set of pairwise comparisons between indicators within a specific dimension, in the form of -3, -2, 0, 2, 3 values (representing the relative importance of one indicator over another).
    //2. It constructs a pairwise comparison matrix based on these comparisons.
    //3. It applies the Power Method to calculate the principal eigenvector of this matrix, which represents the relative weights of the indicators. (The main mathematics for this is in the MultiplyMatrixByVector method, which is called repeatedly until convergence.)
    //4. It returns a dictionary mapping each indicator to its calculated weight.

    public static Dictionary<string, float> CalculateWeightsForDimension(DimensionComparison currentDimension, Dictionary<string, int> pairwiseScores)
    {
        float[,] matrix = BuildMatrix(currentDimension, pairwiseScores, out List<string> indicatorList);
        int n = indicatorList.Count;

        //Failsafe: If there are no indicators, we return an empty dictionary.
        if (n == 0) return new Dictionary<string, float>();

        //Launch the Power Method to calculate the principal eigenvector. The second parameter is the epsilon (convergence threshold), and the third parameter is the maximum number of iterations allowed.
        float[] finalEigenvector = CalculateEigenvector(matrix, 0.0001f, 100);

        //Map the eigenvector values to the corresponding indicators
        Dictionary<string, float> indicatorWeights = new Dictionary<string, float>();
        for (int i = 0; i < n; i++)
        {
            indicatorWeights.Add(indicatorList[i], finalEigenvector[i]);
        }

        return indicatorWeights;
    }

    // SESAM-D26: Saaty's random index for 0..11 indicators (the largest dimension has 11).
    private static readonly float[] RandomIndex = { 0f, 0f, 0f, 0.58f, 0.90f, 1.12f, 1.24f, 1.32f, 1.41f, 1.45f, 1.49f, 1.51f };

    // SESAM-D26: how much the comparisons contradict each other: 0 = not at all, about 1 = like random answers.
    public static float CalculateConsistencyRatio(DimensionComparison dimension, Dictionary<string, int> pairwiseScores)
    {
        float[,] matrix = BuildMatrix(dimension, pairwiseScores, out List<string> indicatorList);
        int n = indicatorList.Count;
        if (n < 3) return 0f; // two indicators cannot contradict each other

        float[] weights = CalculateEigenvector(matrix, 0.0001f, 100);
        float[] weighted = MultiplyMatrixByVector(matrix, weights);
        float lambda = 0f;
        for (int i = 0; i < n; i++) lambda += weighted[i] / weights[i] / n;

        float consistencyIndex = (lambda - n) / (n - 1);
        return consistencyIndex / RandomIndex[n < RandomIndex.Length ? n : RandomIndex.Length - 1];
    }

    private static float[,] BuildMatrix(DimensionComparison currentDimension, Dictionary<string, int> pairwiseScores, out List<string> indicatorList)
    {
        //Extract all unique indicators present in this specific dimension
        HashSet<string> uniqueIndicators = new HashSet<string>();
        foreach (var comparison in currentDimension.comparisons)
        {
            uniqueIndicators.Add(comparison.indicator_a);
            uniqueIndicators.Add(comparison.indicator_b);
        }

        //Here we convert the HashSet to a List to have a fixed order of indicators, which is important for matrix operations.
        indicatorList = uniqueIndicators.ToList();
        int n = indicatorList.Count;

        //Initialize the N x N square matrix (all 1 by default for the diagonal and missing data)
        float[,] matrix = new float[n, n];
        for (int i = 0; i < n; i++)
        {
            for (int j = 0; j < n; j++)
            {
                matrix[i, j] = 1f;
            }
        }

        //Fill the matrix using the real data saved by the Radio Buttons
        foreach (var comparison in currentDimension.comparisons)
        {
            int idxA = indicatorList.IndexOf(comparison.indicator_a);
            int idxB = indicatorList.IndexOf(comparison.indicator_b);

            //we generate the same key used in your SESAMView C#
            string comparisonKey = $"{comparison.indicator_a}_{comparison.indicator_b}";

            if (pairwiseScores.TryGetValue(comparisonKey, out int uiValue))
            {
                // Converto to AHP scale
                float saatyValue = MapUIToSaatyScale(uiValue);

                matrix[idxA, idxB] = saatyValue;
                matrix[idxB, idxA] = 1f / saatyValue;
            }
        }

        return matrix;
    }

    //
    //All the methods that follow are mathematical methods used to calculate the principal eigenvector of a pairwise comparison matrix using the Power Method.
    //

    //This method converts the UI values from the Radio Buttons to the Saaty scale used in AHP
    private static float MapUIToSaatyScale(int uiValue)
    {
        switch (uiValue)
        {
            case -3: return 3f;
            case -2: return 2f;
            case 0: return 1f;
            case 2: return 1f / 2f;
            case 3: return 1f / 3f;
            default: return 1f;
        }
    }

    //Calculate the principal eigenvector using the Power Method
    private static float[] CalculateEigenvector(float[,] matrix, float epsilon, int maxIterations)
    {
        int n = matrix.GetLength(0);
        float[] currentVector = new float[n];

        //Initialize the vector with equal values (1 for each indicator)
        for (int i = 0; i < n; i++) currentVector[i] = 1f;

        float maxDifference = 1f;
        int currentIteration = 0;

        while (maxDifference > epsilon && currentIteration < maxIterations)
        {
            float[] nextVector = MultiplyMatrixByVector(matrix, currentVector);
            nextVector = NormalizeVector(nextVector);

            maxDifference = 0f;
            for (int i = 0; i < n; i++)
            {
                float diff = System.Math.Abs(nextVector[i] - currentVector[i]);
                if (diff > maxDifference) maxDifference = diff;
            }

            currentVector = nextVector;
            currentIteration++;
        }

        return currentVector;
    }

    //This method multiplies a square matrix by a vector.
    //This is used as the main mathematics for the Power Method, where we repeatedly multiply the pairwise comparison matrix by the current eigenvector estimate to converge to the principal eigenvector.
    //The exact number of iterations is determined by the convergence criteria (epsilon) and the maximum number of iterations allowed.
    //This method repeats the multiplications until the difference between the current and next eigenvector estimates is less than epsilon or until the maximum number of iterations is reached.
    
    //Epsilon in this script equals 0.0001f, which is a common threshold for convergence in numerical methods.
    //The number of iterations is also limited to 100 to prevent infinite loops in case of non-convergence.
    private static float[] MultiplyMatrixByVector(float[,] matrix, float[] vector)
    {
        int n = vector.Length;
        float[] result = new float[n];

        for (int i = 0; i < n; i++)
        {
            float sum = 0f;
            for (int j = 0; j < n; j++)
            {
                sum += matrix[i, j] * vector[j];
            }
            result[i] = sum;
        }
        return result;
    }

    //This method normalizes a vector so that the sum of its elements equals 1.
    //This is important in the context of AHP, as the weights of indicators should sum to 1.
    private static float[] NormalizeVector(float[] vector)
    {
        int n = vector.Length;
        float sum = 0f;
        float[] result = new float[n];

        for (int i = 0; i < n; i++) sum += vector[i];
        for (int i = 0; i < n; i++) result[i] = (sum > 0) ? vector[i] / sum : 0f;

        return result;
    }

}