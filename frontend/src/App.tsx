import React, { useState, useEffect } from 'react';
import { AgentType, ValidationResponse } from '@shared/types';
import AgentSelector from './components/AgentSelector';
import ScheduleInput from './components/ScheduleInput';
import ValidationResult from './components/ValidationResult';
import { validateSchedule, getAvailableAgents } from './api/client';

function App() {
  const [scheduleText, setScheduleText] = useState('');
  const [availableAgents, setAvailableAgents] = useState<AgentType[]>([]);
  const [selectedAgents, setSelectedAgents] = useState<AgentType[]>([]);
  const [isValidating, setIsValidating] = useState(false);
  const [validationResponse, setValidationResponse] = useState<ValidationResponse | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    loadAvailableAgents();
  }, []);

  const loadAvailableAgents = async () => {
    try {
      const agents = await getAvailableAgents();
      setAvailableAgents(agents);
      setSelectedAgents(agents);
    } catch (err) {
      setError('利用可能なエージェントの取得に失敗しました');
      console.error(err);
    }
  };

  const handleValidate = async () => {
    if (!scheduleText.trim() || selectedAgents.length === 0) {
      setError('スケジュールテキストと少なくとも1つのエージェントを選択してください');
      return;
    }

    setIsValidating(true);
    setError(null);
    setValidationResponse(null);

    try {
      const response = await validateSchedule({
        text: scheduleText,
        selectedAgents,
        validationMode: 'standard',
      });

      setValidationResponse(response);
    } catch (err) {
      const errorMessage = err instanceof Error ? err.message : '検証に失敗しました';
      setError(errorMessage);
      console.error(err);
    } finally {
      setIsValidating(false);
    }
  };

  return (
    <div className="min-h-screen bg-gradient-to-br from-gray-50 to-gray-100">
      <div className="container mx-auto px-4 py-8">
        <header className="text-center mb-8">
          <h1 className="text-4xl font-bold text-gray-800 mb-2">
            LLM Schedule Validator
          </h1>
          <p className="text-gray-600">
            複数のAIエージェントでスケジュールを多角的に検証
          </p>
        </header>

        <div className="space-y-6">
          <AgentSelector
            availableAgents={availableAgents}
            selectedAgents={selectedAgents}
            onSelectionChange={setSelectedAgents}
          />

          <ScheduleInput
            value={scheduleText}
            onChange={setScheduleText}
            onValidate={handleValidate}
            isValidating={isValidating}
            disabled={selectedAgents.length === 0}
          />

          {error && (
            <div className="bg-red-50 border border-red-200 rounded-lg p-4 text-red-700">
              <strong>エラー:</strong> {error}
            </div>
          )}

          {validationResponse && (
            <ValidationResult response={validationResponse} />
          )}
        </div>

        <footer className="mt-12 text-center text-sm text-gray-500">
          <p>Claude, GPT, Gemini, Grok による多角的スケジュール検証ツール</p>
        </footer>
      </div>
    </div>
  );
}

export default App;
