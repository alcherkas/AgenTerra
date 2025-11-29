import { useState, useRef, type DragEvent, type ChangeEvent } from 'react';
import { Upload, File, X, Loader2 } from '../icons/Icons';
import { uploadDocument } from '../../api/client';
import type { DocumentReadResponse } from '../../api/types';

interface DocumentUploadProps {
  onDocumentUploaded?: (doc: DocumentReadResponse) => void;
  onInsertText?: (text: string) => void;
}

export function DocumentUpload({ onDocumentUploaded, onInsertText }: DocumentUploadProps) {
  const [isDragging, setIsDragging] = useState(false);
  const [isUploading, setIsUploading] = useState(false);
  const [uploadedDoc, setUploadedDoc] = useState<DocumentReadResponse | null>(null);
  const [error, setError] = useState<string | null>(null);
  const fileInputRef = useRef<HTMLInputElement>(null);

  const handleDragOver = (e: DragEvent) => {
    e.preventDefault();
    setIsDragging(true);
  };

  const handleDragLeave = (e: DragEvent) => {
    e.preventDefault();
    setIsDragging(false);
  };

  const handleDrop = async (e: DragEvent) => {
    e.preventDefault();
    setIsDragging(false);
    
    const files = e.dataTransfer.files;
    if (files.length > 0) {
      await handleFile(files[0]);
    }
  };

  const handleFileSelect = async (e: ChangeEvent<HTMLInputElement>) => {
    const files = e.target.files;
    if (files && files.length > 0) {
      await handleFile(files[0]);
    }
  };

  const handleFile = async (file: File) => {
    setError(null);
    setIsUploading(true);
    
    try {
      const response = await uploadDocument(file);
      setUploadedDoc(response);
      onDocumentUploaded?.(response);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to upload document');
    } finally {
      setIsUploading(false);
    }
  };

  const handleClear = () => {
    setUploadedDoc(null);
    setError(null);
    if (fileInputRef.current) {
      fileInputRef.current.value = '';
    }
  };

  const handleInsert = () => {
    if (uploadedDoc) {
      onInsertText?.(`[Document: ${uploadedDoc.fileName}]\n\n${uploadedDoc.text}`);
      handleClear();
    }
  };

  return (
    <div className="w-full">
      <input
        ref={fileInputRef}
        type="file"
        accept=".txt,.md,.markdown,.pdf"
        onChange={handleFileSelect}
        className="hidden"
      />

      {uploadedDoc ? (
        // Document preview
        <div className="bg-slate-50 border border-slate-200 rounded-lg p-3">
          <div className="flex items-center gap-3">
            <div className="w-10 h-10 bg-blue-100 rounded-lg flex items-center justify-center flex-shrink-0">
              <File className="w-5 h-5 text-blue-600" />
            </div>
            <div className="flex-1 min-w-0">
              <div className="font-medium text-sm text-slate-900 truncate">
                {uploadedDoc.fileName}
              </div>
              <div className="text-xs text-slate-500">
                {uploadedDoc.characterCount.toLocaleString()} characters
                {uploadedDoc.pageCount && ` · ${uploadedDoc.pageCount} pages`}
              </div>
            </div>
            <div className="flex items-center gap-2">
              <button
                onClick={handleInsert}
                className="text-sm text-blue-600 hover:text-blue-700 font-medium"
              >
                Insert
              </button>
              <button
                onClick={handleClear}
                className="p-1 text-slate-400 hover:text-slate-600"
              >
                <X className="w-4 h-4" />
              </button>
            </div>
          </div>
        </div>
      ) : (
        // Upload zone
        <div
          onDragOver={handleDragOver}
          onDragLeave={handleDragLeave}
          onDrop={handleDrop}
          onClick={() => fileInputRef.current?.click()}
          className={`
            border-2 border-dashed rounded-lg p-6 text-center cursor-pointer transition-colors
            ${isDragging
              ? 'border-blue-400 bg-blue-50'
              : 'border-slate-300 hover:border-slate-400 bg-slate-50 hover:bg-slate-100'
            }
            ${isUploading ? 'pointer-events-none opacity-50' : ''}
          `}
        >
          {isUploading ? (
            <Loader2 className="w-8 h-8 text-blue-500 animate-spin mx-auto mb-2" />
          ) : (
            <Upload className="w-8 h-8 text-slate-400 mx-auto mb-2" />
          )}
          <div className="text-sm text-slate-600">
            {isUploading
              ? 'Uploading...'
              : 'Drag & drop a file here, or click to select'
            }
          </div>
          <div className="text-xs text-slate-400 mt-1">
            Supports .txt, .md, .pdf
          </div>
        </div>
      )}

      {error && (
        <div className="mt-2 text-sm text-red-600">
          {error}
        </div>
      )}
    </div>
  );
}
