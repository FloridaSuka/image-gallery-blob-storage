const uploadForm = document.getElementById("uploadForm");
const fileInput = document.getElementById("fileInput");
const fileLabel = document.getElementById("fileLabel");
const uploadButton = document.getElementById("uploadButton");
const refreshButton = document.getElementById("refreshButton");
const statusBanner = document.getElementById("statusBanner");
const gallery = document.getElementById("gallery");
const galleryMeta = document.getElementById("galleryMeta");
const imageCardTemplate = document.getElementById("imageCardTemplate");

function setStatus(message, tone = "") {
    statusBanner.textContent = message;
    statusBanner.className = "status-banner";

    if (tone) {
        statusBanner.classList.add(tone);
    }
}

function setBusy(isBusy) {
    uploadButton.disabled = isBusy;
    refreshButton.disabled = isBusy;
}

function extractFileName(imageUrl) {
    try {
        const url = new URL(imageUrl);
        const pathSegments = url.pathname.split("/").filter(Boolean);
        return decodeURIComponent(pathSegments[pathSegments.length - 1] ?? imageUrl);
    } catch {
        return imageUrl;
    }
}

function renderEmptyState() {
    gallery.innerHTML = "";

    const emptyState = document.createElement("div");
    emptyState.className = "empty-state";
    emptyState.textContent = "No images yet. Upload one to test the backend flow.";

    gallery.appendChild(emptyState);
}

function buildImageContentUrl(fileName) {
    return `/api/images/content/${encodeURIComponent(fileName)}`;
}

async function loadImages() {
    galleryMeta.textContent = "Loading images...";
    refreshButton.disabled = true;

    try {
        const response = await fetch("/api/images");
        if (!response.ok) {
            throw new Error("Unable to load images.");
        }

        const images = await response.json();
        gallery.innerHTML = "";

        if (!Array.isArray(images) || images.length === 0) {
            galleryMeta.textContent = "0 images stored";
            renderEmptyState();
            return;
        }

        images.forEach((imageUrl) => {
            const fileName = extractFileName(imageUrl);
            const fragment = imageCardTemplate.content.cloneNode(true);
            const card = fragment.querySelector(".image-card");
            const image = fragment.querySelector("img");
            const name = fragment.querySelector(".image-name");
            const link = fragment.querySelector(".image-link");
            const deleteButton = fragment.querySelector(".delete-button");
            const contentUrl = buildImageContentUrl(fileName);

            image.src = contentUrl;
            image.alt = fileName;
            name.textContent = fileName;
            link.href = contentUrl;
            deleteButton.dataset.fileName = fileName;

            deleteButton.addEventListener("click", async () => {
                const confirmed = window.confirm(`Delete "${fileName}" from blob storage?`);
                if (!confirmed) {
                    return;
                }

                deleteButton.disabled = true;
                setStatus(`Deleting ${fileName}...`);

                try {
                    const deleteResponse = await fetch(`/api/images/${encodeURIComponent(fileName)}`, {
                        method: "DELETE"
                    });

                    if (!deleteResponse.ok) {
                        throw new Error("Unable to delete image.");
                    }

                    card.remove();
                    setStatus(`Deleted ${fileName}.`, "success");

                    if (!gallery.querySelector(".image-card")) {
                        galleryMeta.textContent = "0 images stored";
                        renderEmptyState();
                    } else {
                        galleryMeta.textContent = `${gallery.querySelectorAll(".image-card").length} images stored`;
                    }
                } catch (error) {
                    setStatus(error.message || "Unable to delete image.", "error");
                    deleteButton.disabled = false;
                }
            });

            gallery.appendChild(fragment);
        });

        galleryMeta.textContent = `${images.length} image${images.length === 1 ? "" : "s"} stored`;
    } catch (error) {
        gallery.innerHTML = "";
        galleryMeta.textContent = "Unable to load images";
        setStatus(error.message || "Unable to load images.", "error");
        renderEmptyState();
    } finally {
        refreshButton.disabled = false;
    }
}

fileInput.addEventListener("change", () => {
    const selectedFile = fileInput.files?.[0];
    fileLabel.textContent = selectedFile ? selectedFile.name : "Choose an image";
});

uploadForm.addEventListener("submit", async (event) => {
    event.preventDefault();

    const file = fileInput.files?.[0];
    if (!file) {
        setStatus("Choose an image before uploading.", "error");
        return;
    }

    const formData = new FormData();
    formData.append("file", file);

    setBusy(true);
    setStatus(`Uploading ${file.name}...`);

    try {
        const response = await fetch("/api/images/upload", {
            method: "POST",
            body: formData
        });

        if (!response.ok) {
            throw new Error("Upload failed.");
        }

        const payload = await response.json();
        uploadForm.reset();
        fileLabel.textContent = "Choose an image";
        setStatus(`Uploaded ${extractFileName(payload.url || file.name)}.`, "success");

        await loadImages();
    } catch (error) {
        setStatus(error.message || "Upload failed.", "error");
    } finally {
        setBusy(false);
    }
});

refreshButton.addEventListener("click", loadImages);

loadImages();
