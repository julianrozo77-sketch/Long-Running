import { describe, it, expect } from 'vitest';
import { render, screen } from '@testing-library/react';
import { ProgressBar } from '../ProgressBar';

describe('ProgressBar', () => {
  it('renders correct width percentage', () => {
    render(<ProgressBar progress={30} visible={true} />);
    const progressbar = screen.getByRole('progressbar');
    const fill = progressbar.firstElementChild as HTMLElement;
    expect(fill.style.width).toBe('30%');
  });

  it('has ARIA attributes', () => {
    render(<ProgressBar progress={45} visible={true} />);
    const progressbar = screen.getByRole('progressbar');
    expect(progressbar).toHaveAttribute('aria-valuenow', '45');
    expect(progressbar).toHaveAttribute('aria-valuemin', '0');
    expect(progressbar).toHaveAttribute('aria-valuemax', '100');
    expect(progressbar).toHaveAttribute('aria-label', 'Processing progress');
  });

  it('does not render when not visible', () => {
    render(<ProgressBar progress={50} visible={false} />);
    expect(screen.queryByRole('progressbar')).toBeNull();
  });

  it('shows 100% with green color when complete', () => {
    render(<ProgressBar progress={100} visible={true} />);
    const progressbar = screen.getByRole('progressbar');
    const fill = progressbar.firstElementChild as HTMLElement;
    expect(fill.style.width).toBe('100%');
    expect(fill.style.backgroundColor).toBe('rgb(25, 135, 84)');
  });
});
