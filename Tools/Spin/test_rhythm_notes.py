"""Check keyboard note metadata generation without Unity or changing project assets."""

from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch

import generate_chapter_two as chapter


class RhythmNoteGenerationTests(unittest.TestCase):
    def test_galaxy_one_first_contact_stays_primary_taps(self):
        source = chapter.content_path("FirstContact.asset").read_bytes()
        with tempfile.TemporaryDirectory() as temporary:
            path = Path(temporary) / "FirstContact.asset"
            path.write_bytes(source)
            with patch.object(chapter, "content_path", return_value=path):
                chapter.write_lesson_track(chapter.LESSONS[0], chapter.make_lesson_chart(0))
                self.assertEqual(path.read_bytes(), source)
                chapter.write_lesson_track(chapter.LESSONS[0], chapter.make_lesson_chart(0))
                self.assertEqual(path.read_bytes(), source)
        text = source.decode("utf-8")
        self.assertNotIn("    kind:", text)
        self.assertNotIn("    keyRole:", text)
        self.assertNotIn("    durationBeats:", text)

    def test_other_lessons_keep_their_tap_charts(self):
        for index, lesson in enumerate(chapter.LESSONS[1:], start=1):
            source = chapter.content_path(lesson.stem + ".asset").read_bytes()
            with tempfile.TemporaryDirectory() as temporary:
                path = Path(temporary) / (lesson.stem + ".asset")
                path.write_bytes(source)
                with patch.object(chapter, "content_path", return_value=path):
                    chapter.write_lesson_track(lesson, chapter.make_lesson_chart(index))
                self.assertEqual(path.read_bytes(), source)


if __name__ == "__main__":
    unittest.main()
