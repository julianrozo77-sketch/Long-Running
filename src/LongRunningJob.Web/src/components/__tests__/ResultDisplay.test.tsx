import { describe, it, expect } from 'vitest';
import { render, screen } from '@testing-library/react';
import { ResultDisplay } from '../ResultDisplay';

describe('ResultDisplay', () => {
  it('shows partial text', () => {
    render(<ResultDisplay result="abc" visible={true} />);
    const textarea = screen.getByLabelText('Result');
    expect(textarea).toHaveValue('abc');
  });

  it('shows aria-live announcement when completed', () => {
    render(<ResultDisplay result="test" visible={true} isCompleted={true} />);
    expect(screen.getByText(/Processing complete/)).toBeInTheDocument();
  });

  it('does not show aria-live announcement when not completed', () => {
    render(<ResultDisplay result="test" visible={true} isCompleted={false} />);
    expect(screen.queryByText(/Processing complete/)).toBeNull();
  });

  it('does not render when not visible', () => {
    render(<ResultDisplay result="test" visible={false} />);
    expect(screen.queryByLabelText('Result')).toBeNull();
  });
});
