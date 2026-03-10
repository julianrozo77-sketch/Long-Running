import { describe, it, expect } from 'vitest';
import { render, screen } from '@testing-library/react';
import { ConnectionIndicator } from '../ConnectionIndicator';

describe('ConnectionIndicator', () => {
  it('shows Connected with green indicator', () => {
    render(<ConnectionIndicator status="connected" />);
    expect(screen.getByText('Connected')).toBeInTheDocument();
    expect(
      screen.getByLabelText('Connection status: Connected')
    ).toBeInTheDocument();
  });

  it('shows Disconnected with red indicator', () => {
    render(<ConnectionIndicator status="disconnected" />);
    expect(screen.getByText('Disconnected')).toBeInTheDocument();
    expect(
      screen.getByLabelText('Connection status: Disconnected')
    ).toBeInTheDocument();
  });
});
