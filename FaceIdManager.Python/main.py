import cv2
import numpy as np

from fastapi import FastAPI, UploadFile, File, HTTPException

from app.services.face_recognition import FaceRecognitionService
from app.schemas.face_analysis import (
    FaceAnalysisResponse,
    DetectedFaceResponse
)

app = FastAPI(
    title="FaceIdManager Python Service",
    description="Face detection and recognition service",
    version="1.0.0"
)

face_service = FaceRecognitionService()

@app.get("/health")
async def heaith_check():
    return {
        "status": "heaithy",
        "service": "FaceIdManager.Python"
    }

@app.post(
    "/api/faces/analyze",
    response_model=FaceAnalysisResponse
)
async def analyze_face(file: UploadFile = File(...)):
    if file.content_type not in ["image/jpeg", "image/png"]:
        raise HTTPException(
            status_code=400,
            detail="Only JPEG and PNG images are supported."
        )

    image_bytes = await file.read()

    if not image_bytes:
        raise HTTPException(
            status_code=400,
            detail="Uploaded file is empty."
        )

    if len(image_bytes) > 5 * 1024 * 1024:
        raise HTTPException(
            status_code=413,
            detail="Image size must not exceed 5 MB."
        )

    image_array = np.frombuffer(image_bytes, np.uint8)
    image = cv2.imdecode(image_array, cv2.IMREAD_COLOR)

    if image is None:
        raise HTTPException(
            status_code=400,
            detail="Invalid image file."
        )

    detected_faces = face_service.get_faces(image)

    faces = []

    for face in detected_faces:
        faces.append(
            DetectedFaceResponse(
                bounding_box=face.bbox.tolist(),
                detection_score=float(face.det_score),
                embedding=face.normed_embedding.tolist()
            )
        )

    return FaceAnalysisResponse(
        faces_detected=len(faces),
        faces=faces
    )