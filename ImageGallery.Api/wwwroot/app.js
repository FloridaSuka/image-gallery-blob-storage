const SESSION_STORAGE_KEY = 'stillframe_session';
const PUBLIC_GALLERY_ENABLED_KEY = 'stillframe_public_gallery_enabled';
const PUBLIC_PAGE_SIZE = 10;

const authView = document.getElementById('authView');
const galleryView = document.getElementById('galleryView');
const loginTab = document.getElementById('loginTab');
const signupTab = document.getElementById('signupTab');
const loginForm = document.getElementById('loginForm');
const signupForm = document.getElementById('signupForm');
const loginButton = document.getElementById('loginButton');
const signupButton = document.getElementById('signupButton');
const authStatus = document.getElementById('authStatus');

const sessionBar = document.getElementById('sessionBar');
const sessionEmail = document.getElementById('sessionEmail');
const logoutButton = document.getElementById('logoutButton');

const uploadForm = document.getElementById('uploadForm');
const uploadButton = document.getElementById('uploadButton');
const refreshButton = document.getElementById('refreshButton');
const fileInput = document.getElementById('fileInput');
const fileLabel = document.getElementById('fileLabel');
const dropzone = document.getElementById('dropzone');
const publicToggle = document.getElementById('publicToggle');
const showPublicToggle = document.getElementById('showPublicToggle');

const galleryStatus = document.getElementById('galleryStatus');
const galleryMeta = document.getElementById('galleryMeta');
const gallery = document.getElementById('gallery');
const imageCountStat = document.getElementById('imageCountStat');
const storageStat = document.getElementById('storageStat');
const latestUploadStat = document.getElementById('latestUploadStat');
const publicCountStat = document.getElementById('publicCountStat');

const publicGalleryPanel = document.getElementById('publicGalleryPanel');
const publicGalleryMeta = document.getElementById('publicGalleryMeta');
const publicGallery = document.getElementById('publicGallery');
const loadMorePublicButton = document.getElementById('loadMorePublicButton');

const imageCardTemplate = document.getElementById('imageCardTemplate');
const previewModal = document.getElementById('previewModal');
const previewImage = document.getElementById('previewImage');
const previewTitle = document.getElementById('previewTitle');
const previewDescription = document.getElementById('previewDescription');
const previewCloseButton = document.getElementById('previewCloseButton');

let publicGalleryNextSkip = 0;
let publicGalleryHasMore = false;

function setStatus(element, message, tone = '') {
  element.textContent = message;
  element.className = 'inline-status';

  if (tone) {
    element.classList.add(tone);
  }
}

function setAuthMode(mode) {
  const isLogin = mode === 'login';
  loginForm.classList.toggle('hidden', !isLogin);
  signupForm.classList.toggle('hidden', isLogin);
  loginTab.classList.toggle('is-active', isLogin);
  signupTab.classList.toggle('is-active', !isLogin);
  loginTab.setAttribute('aria-selected', String(isLogin));
  signupTab.setAttribute('aria-selected', String(!isLogin));
  setStatus(authStatus, '');
}

function readSession() {
  try {
    const value = localStorage.getItem(SESSION_STORAGE_KEY);
    if (!value) {
      return null;
    }

    const session = JSON.parse(value);
    if (!session?.token || !session?.expiresAtUtc) {
      localStorage.removeItem(SESSION_STORAGE_KEY);
      return null;
    }

    if (new Date(session.expiresAtUtc).getTime() <= Date.now()) {
      localStorage.removeItem(SESSION_STORAGE_KEY);
      return null;
    }

    return session;
  } catch {
    localStorage.removeItem(SESSION_STORAGE_KEY);
    return null;
  }
}

function writeSession(session) {
  localStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify(session));
}

function clearSession() {
  localStorage.removeItem(SESSION_STORAGE_KEY);
}

function readPublicGalleryPreference() {
  const value = localStorage.getItem(PUBLIC_GALLERY_ENABLED_KEY);
  return value === null ? true : value === 'true';
}

function writePublicGalleryPreference(isEnabled) {
  localStorage.setItem(PUBLIC_GALLERY_ENABLED_KEY, String(isEnabled));
}

function updateVisibleView() {
  const session = readSession();
  const isAuthenticated = Boolean(session);

  authView.classList.toggle('hidden', isAuthenticated);
  galleryView.classList.toggle('hidden', !isAuthenticated);
  sessionBar.classList.toggle('hidden', !isAuthenticated);
  sessionEmail.textContent = session?.email ?? '';

  if (!isAuthenticated) {
    gallery.innerHTML = '';
    publicGallery.innerHTML = '';
    galleryMeta.textContent = 'Sign in to view your gallery';
    publicGalleryMeta.textContent = 'Sign in to view the public gallery';
    imageCountStat.textContent = '0';
    storageStat.textContent = '0 B';
    latestUploadStat.textContent = 'No uploads yet';
    publicCountStat.textContent = '0 / 5';
    publicGalleryPanel.classList.add('hidden');
  }
}

async function apiFetch(url, options = {}) {
  const session = readSession();
  const headers = new Headers(options.headers || {});

  if (session?.token) {
    headers.set('Authorization', `Bearer ${session.token}`);
  }

  const response = await fetch(url, {
    ...options,
    headers,
  });

  if (response.status === 401) {
    clearSession();
    updateVisibleView();
    setAuthMode('login');
    setStatus(
      authStatus,
      'Your session expired. Please log in again.',
      'error',
    );
    throw new Error('Your session expired. Please log in again.');
  }

  return response;
}

function formatBytes(bytes) {
  if (!Number.isFinite(bytes) || bytes <= 0) {
    return '0 B';
  }

  const units = ['B', 'KB', 'MB', 'GB', 'TB'];
  const exponent = Math.min(
    Math.floor(Math.log(bytes) / Math.log(1024)),
    units.length - 1,
  );
  const value = bytes / 1024 ** exponent;
  return `${value.toFixed(value >= 10 || exponent === 0 ? 0 : 1)} ${units[exponent]}`;
}

function formatDate(value) {
  if (!value) {
    return 'Unknown';
  }

  const date = new Date(value);
  if (Number.isNaN(date.getTime())) {
    return 'Unknown';
  }

  return new Intl.DateTimeFormat('en', {
    month: 'short',
    day: 'numeric',
    year: 'numeric',
  }).format(date);
}

function setGalleryBusy(isBusy) {
  uploadButton.disabled = isBusy;
  refreshButton.disabled = isBusy;
}

function setPublicGalleryBusy(isBusy) {
  loadMorePublicButton.disabled = isBusy;
}

function renderEmptyState(target, title, subtitle) {
  target.innerHTML = '';

  const emptyState = document.createElement('div');
  emptyState.className = 'empty-state';
  emptyState.innerHTML = `
        <strong>${title}</strong>
        <span>${subtitle}</span>
    `;

  target.appendChild(emptyState);
}

function getImageDisplayName(imageItem) {
  return (
    imageItem.originalFileName ||
    imageItem.fileName ||
    imageItem.blobName?.split('/').pop() ||
    'Image'
  );
}

function openPreview(imageItem) {
  const displayName = getImageDisplayName(imageItem);

  previewImage.src = imageItem.url;
  previewImage.alt = displayName;
  previewTitle.textContent = displayName;
  previewDescription.textContent = `${formatBytes(imageItem.sizeInBytes)} - ${formatDate(imageItem.uploadedAtUtc)}`;
  previewModal.classList.remove('hidden');
  previewModal.setAttribute('aria-hidden', 'false');
}

function closePreview() {
  previewModal.classList.add('hidden');
  previewModal.setAttribute('aria-hidden', 'true');
  previewImage.src = '';
  previewImage.alt = '';
  previewTitle.textContent = '';
  previewDescription.textContent = '';
}

function updateStats(images) {
  imageCountStat.textContent = String(images.length);
  storageStat.textContent = formatBytes(
    images.reduce((sum, image) => sum + (image.sizeInBytes || 0), 0),
  );
  publicCountStat.textContent = `${images.filter((image) => image.isPublic).length} / 5`;

  if (!images.length) {
    latestUploadStat.textContent = 'No uploads yet';
    return;
  }

  latestUploadStat.textContent = formatDate(images[0].uploadedAtUtc);
}

function createImageCard(imageItem, options = {}) {
  const { showDelete = true, showOwner = false } = options;
  const displayName = getImageDisplayName(imageItem);

  const fragment = imageCardTemplate.content.cloneNode(true);
  const card = fragment.querySelector('.gallery-card');
  const mediaButton = fragment.querySelector('.gallery-card-media');
  const image = mediaButton.querySelector('img');
  const title = fragment.querySelector('.gallery-card-title');
  const meta = fragment.querySelector('.gallery-card-meta');
  const owner = fragment.querySelector('.gallery-card-owner');
  const link = fragment.querySelector('.card-link');
  const deleteButton = fragment.querySelector('.delete-button');
  const visibilityBadge = fragment.querySelector('.visibility-badge');

  image.src = imageItem.url;
  image.alt = displayName;
  title.textContent = displayName;
  meta.textContent = `${formatBytes(imageItem.sizeInBytes)} • ${formatDate(imageItem.uploadedAtUtc)}`;
  link.href = imageItem.url;

  if (imageItem.isPublic) {
    visibilityBadge.textContent = 'Public';
    visibilityBadge.classList.remove('hidden');
  }

  if (showOwner && imageItem.ownerEmail) {
    owner.textContent = imageItem.ownerEmail;
    owner.classList.remove('hidden');
  }

  if (!showDelete) {
    deleteButton.remove();
  }

  mediaButton.addEventListener('click', () => {
    openPreview(imageItem);
  });

  return {
    fragment,
    card,
    deleteButton,
  };
}

async function loadImages() {
  const session = readSession();
  if (!session) {
    updateVisibleView();
    return;
  }

  galleryMeta.textContent = 'Loading your images...';
  refreshButton.disabled = true;

  try {
    const response = await apiFetch('/api/images');
    if (!response.ok) {
      throw new Error('Unable to load your gallery.');
    }

    const images = await response.json();
    gallery.innerHTML = '';
    updateStats(images);

    if (!Array.isArray(images) || images.length === 0) {
      galleryMeta.textContent = '0 images';
      renderEmptyState(
        gallery,
        'Your gallery is empty.',
        "Upload your first image to start building this account's library.",
      );
      return;
    }

    images.forEach((imageItem) => {
      const { fragment, card, deleteButton } = createImageCard(imageItem);
      const displayName = getImageDisplayName(imageItem);

      deleteButton.addEventListener('click', async () => {
        const confirmed = window.confirm(
          `Delete "${displayName}"?`,
        );
        if (!confirmed) {
          return;
        }

        deleteButton.disabled = true;
        setStatus(galleryStatus, `Deleting ${displayName}...`);

        try {
          const deleteResponse = await apiFetch(`/api/images/${imageItem.id}`, {
            method: 'DELETE',
          });

          if (!deleteResponse.ok) {
            throw new Error('Unable to delete image.');
          }

          card.remove();
          setStatus(
            galleryStatus,
            `Deleted ${displayName}.`,
            'success',
          );
          await loadImages();
          await loadPublicImages(false);
        } catch (error) {
          setStatus(
            galleryStatus,
            error.message || 'Unable to delete image.',
            'error',
          );
          deleteButton.disabled = false;
        }
      });

      gallery.appendChild(fragment);
    });

    galleryMeta.textContent = `${images.length} image${images.length === 1 ? '' : 's'}`;
  } catch (error) {
    gallery.innerHTML = '';
    galleryMeta.textContent = 'Unable to load your gallery';
    updateStats([]);
    renderEmptyState(
      gallery,
      'Your gallery is unavailable.',
      'Try refreshing after the connection recovers.',
    );
    setStatus(
      galleryStatus,
      error.message || 'Unable to load your gallery.',
      'error',
    );
  } finally {
    refreshButton.disabled = false;
  }
}

async function loadPublicImages(loadMore = false) {
  if (!readPublicGalleryPreference()) {
    publicGalleryPanel.classList.add('hidden');
    publicGallery.innerHTML = '';
    publicGalleryMeta.textContent = 'Public gallery is hidden';
    loadMorePublicButton.classList.add('hidden');
    return;
  }

  publicGalleryPanel.classList.remove('hidden');
  const skip = loadMore ? publicGalleryNextSkip : 0;

  if (!loadMore) {
    publicGallery.innerHTML = '';
    publicGalleryMeta.textContent = 'Loading public images...';
  }

  setPublicGalleryBusy(true);

  try {
    const response = await apiFetch(
      `/api/images/public?skip=${skip}&take=${PUBLIC_PAGE_SIZE}`,
    );
    if (!response.ok) {
      throw new Error('Unable to load public images.');
    }

    const payload = await response.json();
    const items = Array.isArray(payload.items) ? payload.items : [];

    if (!loadMore && items.length === 0) {
      publicGalleryMeta.textContent = '0 public images';
      renderEmptyState(
        publicGallery,
        'No public images yet.',
        'Public uploads from other users will appear here.',
      );
      publicGalleryHasMore = false;
      loadMorePublicButton.classList.add('hidden');
      return;
    }

    if (!loadMore) {
      publicGallery.innerHTML = '';
    }

    items.forEach((imageItem) => {
      const { fragment } = createImageCard(imageItem, {
        showDelete: false,
        showOwner: true,
      });
      publicGallery.appendChild(fragment);
    });

    publicGalleryNextSkip = payload.nextSkip ?? skip + items.length;
    publicGalleryHasMore = Boolean(payload.hasMore);

    const totalLoaded = publicGallery.querySelectorAll('.gallery-card').length;
    publicGalleryMeta.textContent = `${totalLoaded} public image${totalLoaded === 1 ? '' : 's'}`;
    loadMorePublicButton.classList.toggle('hidden', !publicGalleryHasMore);
  } catch (error) {
    if (!loadMore) {
      publicGallery.innerHTML = '';
      renderEmptyState(
        publicGallery,
        'Public gallery unavailable.',
        'Try again in a moment.',
      );
    }

    publicGalleryMeta.textContent = 'Unable to load public images';
    setStatus(
      galleryStatus,
      error.message || 'Unable to load public images.',
      'error',
    );
  } finally {
    setPublicGalleryBusy(false);
  }
}

async function submitAuthForm(mode, form) {
  const button = mode === 'login' ? loginButton : signupButton;
  button.disabled = true;
  setStatus(
    authStatus,
    mode === 'login' ? 'Signing you in...' : 'Creating your account...',
  );

  try {
    const payload = Object.fromEntries(new FormData(form).entries());
    const response = await fetch(`/api/auth/${mode}`, {
      method: 'POST',
      headers: {
        'Content-Type': 'application/json',
      },
      body: JSON.stringify(payload),
    });

    const responseBody = await response.json().catch(() => ({}));
    if (!response.ok) {
      const errorMessage =
        responseBody.message ||
        (Array.isArray(responseBody.errors)
          ? responseBody.errors.join(' ')
          : null) ||
        `${mode === 'login' ? 'Login' : 'Signup'} failed.`;
      throw new Error(errorMessage);
    }

    writeSession({
      token: responseBody.token,
      expiresAtUtc: responseBody.expiresAtUtc,
      userId: responseBody.userId,
      email: responseBody.email,
    });

    form.reset();
    updateVisibleView();
    setStatus(
      galleryStatus,
      mode === 'login'
        ? 'Signed in successfully.'
        : 'Account created and signed in.',
      'success',
    );
    await loadImages();
    await loadPublicImages(false);
  } catch (error) {
    setStatus(authStatus, error.message || 'Authentication failed.', 'error');
  } finally {
    button.disabled = false;
  }
}

loginTab.addEventListener('click', () => setAuthMode('login'));
signupTab.addEventListener('click', () => setAuthMode('signup'));

loginForm.addEventListener('submit', async (event) => {
  event.preventDefault();
  await submitAuthForm('login', loginForm);
});

signupForm.addEventListener('submit', async (event) => {
  event.preventDefault();
  await submitAuthForm('signup', signupForm);
});

logoutButton.addEventListener('click', () => {
  clearSession();
  updateVisibleView();
  setAuthMode('login');
  setStatus(authStatus, 'You have been logged out.', 'success');
  setStatus(galleryStatus, '');
});

fileInput.addEventListener('change', () => {
  const selectedFile = fileInput.files?.[0];
  fileLabel.textContent = selectedFile ? selectedFile.name : 'or drop one here';
});

['dragenter', 'dragover'].forEach((eventName) => {
  dropzone.addEventListener(eventName, (event) => {
    event.preventDefault();
    dropzone.classList.add('is-dragover');
  });
});

['dragleave', 'drop'].forEach((eventName) => {
  dropzone.addEventListener(eventName, (event) => {
    event.preventDefault();
    dropzone.classList.remove('is-dragover');
  });
});

dropzone.addEventListener('drop', (event) => {
  const droppedFiles = event.dataTransfer?.files;
  if (!droppedFiles?.length) {
    return;
  }

  fileInput.files = droppedFiles;
  fileLabel.textContent = droppedFiles[0].name;
});

uploadForm.addEventListener('submit', async (event) => {
  event.preventDefault();

  const file = fileInput.files?.[0];
  if (!file) {
    setStatus(galleryStatus, 'Choose an image before uploading.', 'error');
    return;
  }

  const formData = new FormData();
  formData.append('file', file);
  formData.append('isPublic', String(publicToggle.checked));

  setGalleryBusy(true);
  setStatus(galleryStatus, `Uploading ${file.name}...`);

  try {
    const response = await apiFetch('/api/images/upload', {
      method: 'POST',
      body: formData,
    });

    const payload = await response.json().catch(() => ({}));
    if (!response.ok) {
      throw new Error(payload.message || 'Upload failed.');
    }

    uploadForm.reset();
    fileLabel.textContent = 'or drop one here';
    publicToggle.checked = false;
    setStatus(
      galleryStatus,
      `Uploaded ${payload.originalFileName || file.name}.`,
      'success',
    );
    await loadImages();
    await loadPublicImages(false);
  } catch (error) {
    setStatus(galleryStatus, error.message || 'Upload failed.', 'error');
  } finally {
    setGalleryBusy(false);
  }
});

refreshButton.addEventListener('click', async () => {
  await loadImages();
  await loadPublicImages(false);
});

showPublicToggle.addEventListener('change', async () => {
  writePublicGalleryPreference(showPublicToggle.checked);
  await loadPublicImages(false);
});

loadMorePublicButton.addEventListener('click', async () => {
  await loadPublicImages(true);
});

previewModal.addEventListener('click', (event) => {
  if (
    event.target instanceof HTMLElement &&
    event.target.dataset.closePreview === 'true'
  ) {
    closePreview();
  }
});

previewCloseButton.addEventListener('click', closePreview);

document.addEventListener('keydown', (event) => {
  if (event.key === 'Escape' && !previewModal.classList.contains('hidden')) {
    closePreview();
  }
});

showPublicToggle.checked = readPublicGalleryPreference();
updateVisibleView();
setAuthMode('login');

if (readSession()) {
  loadImages();
  loadPublicImages(false);
}
