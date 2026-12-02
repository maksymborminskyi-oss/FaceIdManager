from pydantic import BaseModel

class DetectedFaceResponse(BaseModel):
    bounding_box: list[float]
    detection_score: float
    embedding: list[float]

class FaceAnalysisResponse(BaseModel):
    faces_detected: int
    faces: list[DetectedFaceResponse]