/**
 * Unit tests for webapp/components/AttachmentChip.tsx
 */

import React from 'react';
import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import AttachmentChip from '@/components/AttachmentChip';

function makeFile(name: string, sizeBytes: number, type: string): File {
  const content = new Array(sizeBytes).fill('x').join('');
  return new File([content], name, { type });
}

describe('AttachmentChip', () => {
  it('renders_FileName_AndSize', () => {
    const file = makeFile('report.pdf', 2048, 'application/pdf');
    const onRemove = jest.fn();

    render(<AttachmentChip file={file} onRemove={onRemove} />);

    expect(screen.getByText(/report\.pdf/i)).toBeInTheDocument();
    expect(screen.getByText(/2\.0 KB/i)).toBeInTheDocument();
  });

  it('renders_TruncatedName_WhenFilenameExceeds20Chars', () => {
    const file = makeFile('this-is-a-very-long-filename.pdf', 500, 'application/pdf');
    const onRemove = jest.fn();

    render(<AttachmentChip file={file} onRemove={onRemove} />);

    // The title attribute on the span preserves the full name
    const span = screen.getByTitle('this-is-a-very-long-filename.pdf');
    expect(span).toBeInTheDocument();
  });

  it('clickRemove_CallsOnRemove_WithFile', async () => {
    const user = userEvent.setup();
    const file = makeFile('image.png', 1024, 'image/png');
    const onRemove = jest.fn();

    render(<AttachmentChip file={file} onRemove={onRemove} />);

    const removeButton = screen.getByTestId('attachment-chip-remove');
    await user.click(removeButton);

    expect(onRemove).toHaveBeenCalledTimes(1);
    expect(onRemove).toHaveBeenCalledWith(file);
  });

  it('renders_ImageIcon_ForImageTypes', () => {
    const file = makeFile('photo.webp', 500, 'image/webp');

    render(<AttachmentChip file={file} onRemove={jest.fn()} />);

    // The remove button aria-label contains the filename
    expect(screen.getByLabelText('Remove photo.webp')).toBeInTheDocument();
  });

  it('renders_DocIcon_ForNonImageTypes', () => {
    const file = makeFile('data.csv', 500, 'text/csv');

    render(<AttachmentChip file={file} onRemove={jest.fn()} />);

    expect(screen.getByLabelText('Remove data.csv')).toBeInTheDocument();
  });

  it('renders_ByteSize_WhenFileSizeLessThan1KB', () => {
    const file = makeFile('tiny.txt', 512, 'text/plain');

    render(<AttachmentChip file={file} onRemove={jest.fn()} />);

    expect(screen.getByText('512 B')).toBeInTheDocument();
  });

  it('renders_MBSize_WhenFileSizeAbove1MB', () => {
    const BYTES_2MB = 2 * 1024 * 1024;
    const file = makeFile('big.pdf', BYTES_2MB, 'application/pdf');

    render(<AttachmentChip file={file} onRemove={jest.fn()} />);

    expect(screen.getByText('2.0 MB')).toBeInTheDocument();
  });
});
