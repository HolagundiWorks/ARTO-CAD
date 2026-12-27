# 0006. Title block templates

Date: 2026-12-27. Status: accepted.

A title block template is a name, a width and an ordered list of rows. It is kept twice: in the user's library
(`%LOCALAPPDATA%\Arto Sheets\titleblocks.json`) for use in any project, and as a `titleblock/<name>` row in the
project's `.artodb` when a sheet uses it, so that the project draws the same on another computer. Where both have the
name, the project's copy is used. A sheet holds only the name; without one it draws the usual block.

The block is a strip down the right of the sheet in either orientation. Free placement of boxes is not offered.
