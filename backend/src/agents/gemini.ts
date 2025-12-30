import { GoogleGenerativeAI } from '@google/generative-ai';
import { ValidationResult, ValidationMode } from '../../../shared/types';
import { BaseAgent } from './base';

export class GeminiAgent extends BaseAgent {
  private client: GoogleGenerativeAI;

  constructor(apiKey: string, model?: string) {
    super('gemini', apiKey, {
      model: model || 'gemini-2.0-flash-exp',
      maxTokens: 2000,
      temperature: 0.7
    });
    this.client = new GoogleGenerativeAI(apiKey);
  }

  async validate(scheduleText: string, mode: ValidationMode): Promise<ValidationResult> {
    const startTime = Date.now();

    try {
      const prompt = this.createPrompt(scheduleText);
      const model = this.client.getGenerativeModel({ model: this.model! });

      const result = await model.generateContent(prompt);
      const response = await result.response;
      const rawResponse = response.text();

      const parsed = this.parseResponse(rawResponse);
      const processingTime = Date.now() - startTime;

      return {
        agent: this.agentType,
        ...parsed,
        processingTime,
        success: true
      };
    } catch (error) {
      console.error('[Gemini] Validation error:', error);
      return this.createErrorResult(error);
    }
  }
}
