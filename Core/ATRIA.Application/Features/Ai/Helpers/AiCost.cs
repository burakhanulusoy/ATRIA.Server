using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Ai.Helpers;

public static class AiCost
{
    private const decimal TokensPerPrice = 1_000_000m;

    // Dolar, 8 ondalık: tek bir sorunun masrafı 0,0001 doların altında olabilir
    public static decimal Calculate(AiJob job, AiPrice price, AiUsage usage)
    {
        decimal cost = job == AiJob.Transcription
            ? usage.AudioSeconds / 60m * price.Input
            : (usage.InputTokens * price.Input + usage.OutputTokens * (price.Output ?? 0)) / TokensPerPrice;

        return Math.Round(cost, 8, MidpointRounding.AwayFromZero);
    }
}