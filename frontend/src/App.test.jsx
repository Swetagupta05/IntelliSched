import React from 'react';
import { describe, it, expect, vi, beforeEach } from 'vitest';
import { render, screen, fireEvent, waitFor } from '@testing-library/react';
import App from './App';

describe('IntelliSched Dashboard', () => {
  beforeEach(() => {
    localStorage.clear();
    vi.restoreAllMocks();
  });

  it('renders login form when unauthenticated and validates empty submission', async () => {
    render(<App />);
    expect(screen.getByText('IntelliSched')).toBeInTheDocument();

    fireEvent.click(screen.getByRole('button', { name: /sign in/i }));
    expect(await screen.findByRole('alert')).toHaveTextContent('Username and password are required.');
  });

  it('renders dashboard tabs and overview metrics when authenticated', async () => {
    localStorage.setItem('intellisched_token', 'test-jwt-token');
    localStorage.setItem('intellisched_user', 'alice');

    global.fetch = vi.fn().mockResolvedValue({
      ok: true,
      status: 200,
      text: async () => JSON.stringify({
        totalJobs: 12,
        pendingJobs: 3,
        scheduledJobs: 2,
        runningJobs: 1,
        completedJobs: 5,
        failedJobs: 1,
        averageResourceUtilization: 84.5,
        totalDeadlineMisses: 1,
        algorithmComparisons: []
      })
    });

    render(<App />);
    expect(await screen.findByText('System Overview')).toBeInTheDocument();
    await waitFor(() => expect(screen.getByText('12')).toBeInTheDocument());
    expect(screen.getByText('84.5%')).toBeInTheDocument();
  });

  it('surfaces backend error states cleanly', async () => {
    localStorage.setItem('intellisched_token', 'test-jwt-token');
    localStorage.setItem('intellisched_user', 'alice');

    global.fetch = vi.fn().mockResolvedValue({
      ok: false,
      status: 500,
      text: async () => JSON.stringify({ code: 'INTERNAL_ERROR', message: 'Database unavailable' })
    });

    render(<App />);
    expect(await screen.findByRole('alert')).toHaveTextContent('Database unavailable');
  });
});
