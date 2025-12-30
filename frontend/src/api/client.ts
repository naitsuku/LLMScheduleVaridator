import { AgentType, ScheduleInput, ValidationResponse } from '@shared/types';

const API_BASE_URL = '/api';

export async function validateSchedule(input: ScheduleInput): Promise<ValidationResponse> {
  const response = await fetch(`${API_BASE_URL}/validate`, {
    method: 'POST',
    headers: {
      'Content-Type': 'application/json',
    },
    body: JSON.stringify(input),
  });

  if (!response.ok) {
    const error = await response.json();
    throw new Error(error.error || 'Validation failed');
  }

  return response.json();
}

export async function getAvailableAgents(): Promise<AgentType[]> {
  const response = await fetch(`${API_BASE_URL}/agents`);

  if (!response.ok) {
    throw new Error('Failed to fetch available agents');
  }

  const data = await response.json();
  return data.agents;
}
