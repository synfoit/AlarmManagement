// src/pages/ConnectionString.tsx
import React, { useEffect, useMemo, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { BiEdit, BiSolidTrash } from 'react-icons/bi';
import { DataTable } from '../components/DataTable';
import ConfirmDialog from '../features/ui/ConfirmDialog';
import { ToastContainer, useToast } from '../features/ui/Toast';
import { createCrudApi } from '../features/lib/createCrudApi';
import { notifyCollectorsChanged } from '../features/lib/collectorEvents';

/* -------------------------------------------------------------------------- */
/* Route paths — change these to match the paths set in your router           */
/*   <Route path="/Collector-settings" element={<CollectorSettings />} />     */
/*   <Route path="/Collector-settings/:id" element={<CollectorSettings />} /> */
/* -------------------------------------------------------------------------- */
const COLLECTOR_SETTINGS_PATH = '/collector-setting';

type Collector = {
  id: number; // Required by DataTable
  collectorId: number;
  collectorName: string;
  actions?: string;
};

const PAGE_SIZE = 10;

const CollectorList: React.FC = () => {
  const navigate = useNavigate();
  const api = useMemo(() => createCrudApi('collector-configs'), []);

  // Toast notifications (success / error / warning)
  const { toasts, showToast, removeToast } = useToast();

  const [collectors, setCollectors] = useState<Collector[]>([]);
  const [search, setSearch] = useState('');
  const [loading, setLoading] = useState(false);
  const [listLoading, setListLoading] = useState(false);

  const [page, setPage] = useState(1);
  const [sortKey, setSortKey] = useState<keyof Collector | undefined>(
    undefined
  );
  const [sortOrder, setSortOrder] = useState<'asc' | 'desc'>('asc');

  // Delete confirmation modal state
  const [deleteTarget, setDeleteTarget] = useState<{
    collectorId: number;
    collectorName: string;
  } | null>(null);
  const [deleting, setDeleting] = useState(false);

  // ------------------------------------------------------------
  // GET BACKEND MESSAGE
  // ------------------------------------------------------------
  const getBackendMessage = (err: any, fallback: string): string => {
    return (
      err?.response?.data?.message ||
      err?.response?.data?.error ||
      (typeof err?.response?.data === 'string' ? err.response.data : null) ||
      fallback
    );
  };

  // ------------------------------------------------------------
  // GET ALL CollectorS
  // GET /collector-configs/data?includeInactive=false
  // ------------------------------------------------------------
  const fetchCollectors = async () => {
    setListLoading(true);
    try {
      const res = await api.get<any>('data?includeInactive=false');
      const responseData = res?.data;

      const rawList = Array.isArray(responseData?.data)
        ? responseData.data
        : Array.isArray(responseData)
          ? responseData
          : [];

      // DataTable needs an "id" field, so map collectorId to id
      const list: Collector[] = rawList.map((c: any) => ({
        ...c,
        id: c.collectorId,
      }));

      setCollectors(list);
    } catch (err: any) {
      console.error('Failed to load collectors:', err);
      setCollectors([]);

      // Warning toast instead of Swal
      showToast(
        'warning',
        getBackendMessage(
          err,
          'Something went wrong while fetching collectors.'
        )
      );
    } finally {
      setListLoading(false);
    }
  };

  useEffect(() => {
    fetchCollectors();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  // ------------------------------------------------------------
  // ADD / EDIT -> open Collector Settings screen
  // ------------------------------------------------------------
  const handleAdd = () => navigate(COLLECTOR_SETTINGS_PATH);

  const handleEdit = (collectorId: number) =>
    navigate(`${COLLECTOR_SETTINGS_PATH}/${collectorId}`);

  // ------------------------------------------------------------
  // DELETE
  // DELETE /collector-configs/{id}
  // ------------------------------------------------------------
  // Open the delete confirmation modal
  const askDelete = (collectorId: number, collectorName: string) => {
    setDeleteTarget({ collectorId, collectorName });
  };

  // Close the modal (ignored while the delete request is running)
  const cancelDelete = () => {
    if (!deleting) setDeleteTarget(null);
  };

  // Confirmed: call the delete API
  const confirmDelete = async () => {
    if (!deleteTarget) return;

    const { collectorId } = deleteTarget;

    try {
      setDeleting(true);

      await api.delete(`${collectorId}`);

      setDeleteTarget(null);
      showToast('success', 'Collector has been deleted successfully.');

      await fetchCollectors();

      // Tell other screens that the collector list has changed
      notifyCollectorsChanged();
    } catch (err: any) {
      console.error('Delete collector failed:', err);

      setDeleteTarget(null);
      showToast('error', getBackendMessage(err, 'Delete failed.'));
    } finally {
      setDeleting(false);
    }
  };

  // ------------------------------------------------------------
  // SEARCH
  // ------------------------------------------------------------
  const filteredCollectors = useMemo(() => {
    const term = search.trim().toLowerCase();
    if (!term) return collectors;

    return collectors.filter((c) =>
      (c.collectorName || '').toLowerCase().includes(term)
    );
  }, [collectors, search]);

  // ------------------------------------------------------------
  // SORT (only when the user clicks a column header)
  // ------------------------------------------------------------
  const sortedCollectors = useMemo(() => {
    // No column selected: keep the same order as the API response
    if (!sortKey) {
      return filteredCollectors;
    }

    const result = [...filteredCollectors];

    result.sort((a, b) => {
      const aValue = a[sortKey] ?? '';
      const bValue = b[sortKey] ?? '';

      if (typeof aValue === 'number' && typeof bValue === 'number') {
        return sortOrder === 'asc' ? aValue - bValue : bValue - aValue;
      }

      return (
        String(aValue)
          .toLowerCase()
          .localeCompare(String(bValue).toLowerCase()) *
        (sortOrder === 'asc' ? 1 : -1)
      );
    });

    return result;
  }, [filteredCollectors, sortKey, sortOrder]);

  // ------------------------------------------------------------
  // PAGINATION
  // ------------------------------------------------------------
  const totalPages = Math.max(
    1,
    Math.ceil(sortedCollectors.length / PAGE_SIZE)
  );

  const paginatedCollectors = useMemo(() => {
    const start = (page - 1) * PAGE_SIZE;
    return sortedCollectors.slice(start, start + PAGE_SIZE);
  }, [sortedCollectors, page]);

  // Keep the current page within the valid range
  useEffect(() => {
    if (page > totalPages) setPage(totalPages);
  }, [page, totalPages]);

  const handleSearch = () => setPage(1);

  const handleClear = () => {
    setSearch('');
    setPage(1);
  };

  // ------------------------------------------------------------
  // SORT HANDLER (asc -> desc -> original API order)
  // ------------------------------------------------------------
  const handleSort = (key: keyof Collector) => {
    if (sortKey !== key) {
      setSortKey(key);
      setSortOrder('asc');
    } else if (sortOrder === 'asc') {
      setSortOrder('desc');
    } else {
      setSortKey(undefined);
      setSortOrder('asc');
    }

    setPage(1);
  };

  // ------------------------------------------------------------
  // UI
  // ------------------------------------------------------------
  return (
    <>
      <h1 className="text-lg font-semibold text-gray-700 uppercase">
        Collector List
      </h1>

      <div className="p-4">
        <div className="bg-white p-4 rounded-lg shadow-lg">
          <div className="flex justify-between items-center mb-4 flex-wrap gap-2">
            <div className="flex items-center gap-2 flex-wrap">
              <input
                placeholder="Search connection..."
                value={search}
                onChange={(e) => {
                  setSearch(e.target.value);
                  setPage(1);
                }}
                onKeyDown={(e) => {
                  if (e.key === 'Enter') handleSearch();
                }}
                className="w-72 border border-gray-300 rounded px-3 py-2 text-sm focus:ring-1 focus:ring-sky-600 focus:outline-none"
              />

              <button
                type="button"
                onClick={handleSearch}
                className="px-4 py-2 text-sm rounded bg-sky-600 text-white hover:bg-sky-700 focus:outline-none"
              >
                Search
              </button>

              {search && (
                <button
                  type="button"
                  onClick={handleClear}
                  className="px-4 py-2 text-sm rounded bg-gray-500 text-white hover:bg-gray-600 focus:outline-none"
                >
                  Clear
                </button>
              )}
            </div>

            <div className="flex items-center gap-2 flex-wrap">
              <button
                type="button"
                onClick={handleAdd}
                className="px-4 py-2 text-sm rounded bg-sky-600 text-white hover:bg-sky-700 focus:outline-none"
              >
                Add Collector
              </button>
            </div>
          </div>

          {listLoading ? (
            <div className="py-10 text-center text-sm text-gray-500">
              Loading collectors...
            </div>
          ) : (
            <DataTable<Collector>
              columns={[
                {
                  label: 'Collector Name',
                  accessor: 'collectorName',
                  sortable: true,
                },
                {
                  label: 'Actions',
                  accessor: 'actions',
                  render: (row: Collector) => (
                    <div className="flex justify-center gap-1">
                      {/* Edit opens the Collector Settings screen */}
                      <button
                        type="button"
                        onClick={() => handleEdit(row.collectorId)}
                        disabled={loading || deleting}
                        className="text-sky-600 hover:text-sky-700 disabled:text-gray-400 disabled:cursor-not-allowed"
                        title="Edit collector"
                      >
                        <BiEdit className="text-xl me-2" />
                      </button>

                      {/* Delete opens the confirmation modal */}
                      <button
                        type="button"
                        onClick={() =>
                          askDelete(row.collectorId, row.collectorName)
                        }
                        disabled={loading || deleting}
                        className="text-red-500 hover:text-red-700 disabled:text-gray-400 disabled:cursor-not-allowed"
                        title="Delete collector"
                      >
                        <BiSolidTrash className="text-xl" />
                      </button>
                    </div>
                  ),
                },
              ]}
              paginatedData={paginatedCollectors}
              search={search}
              setSearch={setSearch}
              sortKey={sortKey}
              sortOrder={sortOrder}
              handleSort={handleSort}
              page={page}
              setPage={setPage}
              totalPages={totalPages}
            />
          )}
        </div>
      </div>

      {/* Delete confirmation modal */}
      <ConfirmDialog
        open={!!deleteTarget}
        title="Delete Collector?"
        message={
          <>
            Are you sure you want to delete{' '}
            <strong className="text-gray-700">
              {deleteTarget?.collectorName}
            </strong>
            ? This action cannot be undone.
          </>
        }
        confirmText="Delete"
        cancelText="Cancel"
        loading={deleting}
        onConfirm={confirmDelete}
        onCancel={cancelDelete}
      />

      {/* Top-right toast notifications */}
      <ToastContainer toasts={toasts} onClose={removeToast} />
    </>
  );
};

export default CollectorList;
